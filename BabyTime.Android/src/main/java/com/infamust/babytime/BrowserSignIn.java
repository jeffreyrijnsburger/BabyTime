package com.infamust.babytime;

import android.app.Activity;
import android.content.ActivityNotFoundException;
import android.content.Intent;
import android.content.SharedPreferences;
import android.net.Uri;
import android.os.Build;
import android.util.Base64;
import android.webkit.CookieManager;
import android.widget.Toast;

import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.SecureRandom;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import javax.net.ssl.HttpsURLConnection;
import org.json.JSONObject;

final class BrowserSignIn {
    private static final String ORIGIN = "https://baby.infamust.com";
    private static final String FLOW = "flow";
    private static final String VERIFIER = "verifier";
    private static final String OPENED = "browserOffered";
    private static final int TIMEOUT = 8_000;
    private static final int URL_SAFE = Base64.URL_SAFE | Base64.NO_PADDING | Base64.NO_WRAP;

    private final Activity activity;
    private final Runnable loadStartPage;
    private final SharedPreferences pending;
    private final ExecutorService network = Executors.newSingleThreadExecutor();
    private boolean starting;
    private boolean checking;

    BrowserSignIn(Activity activity, Runnable loadStartPage) {
        this.activity = activity;
        this.loadStartPage = loadStartPage;
        pending = activity.getSharedPreferences("browser-sign-in", Activity.MODE_PRIVATE);
    }

    void offerOnce() {
        if (pending.getBoolean(OPENED, false)) return;
        pending.edit().putBoolean(OPENED, true).apply();
        start();
    }

    void start() {
        if (starting || checking) return;
        starting = true;
        network.execute(() -> {
            String[] result = beginFlow();
            activity.runOnUiThread(() -> {
                starting = false;
                if (activity.isFinishing() || activity.isDestroyed()) return;
                if (result == null) {
                    message(R.string.browser_sign_in_failed);
                    return;
                }

                Uri url = Uri.parse(ORIGIN + "/android/browser").buildUpon().appendQueryParameter(FLOW, result[0]).build();
                pending.edit().putString(FLOW, result[0]).putString(VERIFIER, result[1]).apply();
                try {
                    activity.startActivity(new Intent(Intent.ACTION_VIEW, url));
                } catch (ActivityNotFoundException ex) {
                    clearFlow();
                    message(R.string.no_app_for_link);
                }
            });
        });
    }

    void resume() {
        String flow = pending.getString(FLOW, null);
        String verifier = pending.getString(VERIFIER, null);
        if (starting || checking || !isToken(flow) || !isToken(verifier)) return;
        checking = true;
        network.execute(() -> {
            Redemption result = redeem(flow, verifier);
            activity.runOnUiThread(() -> {
                checking = false;
                if (activity.isFinishing() || activity.isDestroyed() || !flow.equals(pending.getString(FLOW, null))) return;
                if (result.status == 202) return;
                if (result.status == 410) {
                    clearFlow();
                    message(R.string.browser_sign_in_expired);
                    return;
                }
                if (result.cookies.isEmpty()) {
                    message(R.string.browser_sign_in_failed);
                    return;
                }

                clearFlow();
                applyCookies(result.cookies, 0);
            });
        });
    }

    void websiteSignedIn() {
        // A password sign-in wins over a browser approval left open in another app.
        clearFlow();
    }

    void close() {
        network.shutdownNow();
    }

    private void applyCookies(List<String> cookies, int index) {
        if (index == cookies.size()) {
            CookieManager.getInstance().flush();
            loadStartPage.run();
            return;
        }

        CookieManager.getInstance().setCookie(ORIGIN, cookies.get(index), accepted -> {
            if (activity.isFinishing() || activity.isDestroyed()) return;
            if (Boolean.TRUE.equals(accepted)) applyCookies(cookies, index + 1);
            else message(R.string.browser_sign_in_failed);
        });
    }

    private static String[] beginFlow() {
        HttpsURLConnection connection = null;
        try {
            byte[] secret = new byte[32];
            new SecureRandom().nextBytes(secret);
            String verifier = Base64.encodeToString(secret, URL_SAFE);
            String challenge = Base64.encodeToString(
                MessageDigest.getInstance("SHA-256").digest(verifier.getBytes(StandardCharsets.US_ASCII)), URL_SAFE);
            String name = deviceName();
            connection = post("/android/start", new JSONObject().put("challenge", challenge).put("device", name));
            if (connection.getResponseCode() != 200) return null;
            String flow = new JSONObject(readSmall(connection.getInputStream())).optString(FLOW);
            return isToken(flow) ? new String[] { flow, verifier } : null;
        } catch (Exception ex) {
            return null;
        } finally {
            if (connection != null) connection.disconnect();
        }
    }

    private static Redemption redeem(String flow, String verifier) {
        HttpsURLConnection connection = null;
        try {
            connection = post("/android/sessie", new JSONObject().put(FLOW, flow).put(VERIFIER, verifier));
            int status = connection.getResponseCode();
            List<String> cookies = new ArrayList<>();
            if (status == 204) {
                for (Map.Entry<String, List<String>> header : connection.getHeaderFields().entrySet()) {
                    if ("Set-Cookie".equalsIgnoreCase(header.getKey())) {
                        for (String cookie : header.getValue()) {
                            if (cookie.startsWith("BabyTime.Auth=") || cookie.matches("^BabyTime\\.AuthC[0-9]+=.+"))
                                cookies.add(cookie);
                        }
                    }
                }
            }
            return new Redemption(status, cookies);
        } catch (Exception ex) {
            return new Redemption(0, List.of());
        } finally {
            if (connection != null) connection.disconnect();
        }
    }

    private static HttpsURLConnection post(String path, JSONObject body) throws IOException {
        HttpsURLConnection connection = (HttpsURLConnection) new URL(ORIGIN + path).openConnection();
        connection.setInstanceFollowRedirects(false);
        connection.setConnectTimeout(TIMEOUT);
        connection.setReadTimeout(TIMEOUT);
        connection.setRequestMethod("POST");
        connection.setDoOutput(true);
        connection.setRequestProperty("Content-Type", "application/json; charset=utf-8");
        try (OutputStream stream = connection.getOutputStream()) {
            stream.write(body.toString().getBytes(StandardCharsets.UTF_8));
            return connection;
        } catch (IOException ex) {
            connection.disconnect();
            throw ex;
        }
    }

    private static String readSmall(InputStream input) throws IOException {
        try (InputStream stream = input; ByteArrayOutputStream bytes = new ByteArrayOutputStream()) {
            byte[] buffer = new byte[512];
            for (int length; (length = stream.read(buffer)) != -1;) {
                if (bytes.size() + length > 2_048) throw new IOException("Unexpected BabyTime response size");
                bytes.write(buffer, 0, length);
            }
            return bytes.toString("UTF-8");
        }
    }

    private static boolean isToken(String value) {
        return value != null && value.matches("[A-Za-z0-9_-]{43}");
    }

    private static String deviceName() {
        if (Build.MODEL.startsWith("SM-S938")) return "Samsung Galaxy S25 Ultra";
        if (Build.MODEL.startsWith("SM-S931")) return "Samsung Galaxy S25";
        return Build.MANUFACTURER + " " + Build.MODEL;
    }

    private void clearFlow() {
        pending.edit().remove(FLOW).remove(VERIFIER).apply();
    }

    private void message(int message) {
        Toast.makeText(activity, message, Toast.LENGTH_SHORT).show();
    }

    private static final class Redemption {
        final int status;
        final List<String> cookies;

        Redemption(int status, List<String> cookies) {
            this.status = status;
            this.cookies = cookies;
        }
    }
}
