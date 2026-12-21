package com.infamust.babytime;

import android.Manifest;
import android.app.Activity;
import android.app.AlertDialog;
import android.app.DownloadManager;
import android.content.ActivityNotFoundException;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.graphics.Insets;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Environment;
import android.os.Handler;
import android.os.Looper;
import android.provider.Settings;
import android.view.Gravity;
import android.view.View;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.webkit.CookieManager;
import android.webkit.URLUtil;
import android.webkit.ValueCallback;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceError;
import android.webkit.WebResourceRequest;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.TextView;
import android.widget.Toast;
import android.window.OnBackInvokedDispatcher;

public final class MainActivity extends Activity {
    private static final String HOME = "https://baby.infamust.com/inloggen";
    private static final String HOST = "baby.infamust.com";
    private static final int PICK_FILE = 41;
    private static final int NOTIFICATION_PERMISSION = 42;
    private static final int REMINDER_PERMISSION = 43;

    private final Handler main = new Handler(Looper.getMainLooper());
    private final Runnable refreshFeeding = new Runnable() {
        @Override public void run() {
            FeedingNotification.refresh(MainActivity.this, () -> true, null);
            ReminderSync.refresh(MainActivity.this);
            main.postDelayed(this, 20000);
        }
    };
    private String notificationDestination;
    private int notificationBaby;

    private WebView website;
    private BrowserSignIn browserSignIn;
    private LinearLayout offline;
    private ValueCallback<Uri[]> pendingFile;
    private String failedUrl = HOME;

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        FrameLayout root = new FrameLayout(this);
        root.setBackgroundColor(getColor(R.color.app_background));
        getWindow().setDecorFitsSystemWindows(false);
        root.setOnApplyWindowInsetsListener((view, insets) -> {
            Insets safe = insets.getInsets(WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout());
            Insets keyboard = insets.getInsets(WindowInsets.Type.ime());
            view.setPadding(safe.left, safe.top, safe.right, Math.max(safe.bottom, keyboard.bottom));
            return insets;
        });

        notificationDestination = state == null ? null : state.getString("notification_destination");
        notificationBaby = state == null ? 0 : state.getInt(FeedingNotification.BABY);
        String initialDestination = notificationTarget(getIntent());
        if (initialDestination != null) notificationDestination = initialDestination;

        website = new WebView(this);
        website.setBackgroundColor(getColor(R.color.app_background));
        browserSignIn = new BrowserSignIn(this, () -> {
            website.clearHistory();
            website.loadUrl(notificationDestination != null ? notificationDestination : HOME);
        });
        configureWebsite();
        root.addView(website, fullSize());
        createOfflineView();
        root.addView(offline, fullSize());
        setContentView(root);

        WindowInsetsController bars = getWindow().getInsetsController();
        if (bars != null) {
            int lightBars = WindowInsetsController.APPEARANCE_LIGHT_STATUS_BARS
                | WindowInsetsController.APPEARANCE_LIGHT_NAVIGATION_BARS;
            bars.setSystemBarsAppearance(lightBars, lightBars);
        }

        if (Build.VERSION.SDK_INT >= 33) {
            getOnBackInvokedDispatcher().registerOnBackInvokedCallback(
                OnBackInvokedDispatcher.PRIORITY_DEFAULT, this::goBack);
        }

        if (initialDestination != null || state == null || website.restoreState(state) == null)
            website.loadUrl(notificationDestination != null ? notificationDestination : HOME);
    }

    private void configureWebsite() {
        WebSettings settings = website.getSettings();
        settings.setJavaScriptEnabled(true);
        settings.setUserAgentString(settings.getUserAgentString() + " BabyTimeAndroid/1.5.0");
        settings.setDomStorageEnabled(true);
        settings.setAllowFileAccess(false);
        settings.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);

        CookieManager cookies = CookieManager.getInstance();
        cookies.setAcceptCookie(true);
        cookies.setAcceptThirdPartyCookies(website, false);

        website.setWebViewClient(new WebViewClient() {
            @Override public boolean shouldOverrideUrlLoading(WebView view, WebResourceRequest request) {
                Uri target = request.getUrl();
                if (request.isForMainFrame() && "babytime://start-browser".equals(target.toString())) {
                    browserSignIn.start();
                    return true;
                }
                if (request.isForMainFrame() && "babytime".equals(target.getScheme())
                        && "feeding-notification".equals(target.getHost())) {
                    if (request.hasGesture() && view.getUrl() != null && isBabyTime(Uri.parse(view.getUrl()))) {
                        String child = target.getQueryParameter("baby");
                        try {
                            int baby = Integer.parseInt(child);
                            if (baby > 0) configureFeedingNotification(baby);
                        } catch (NumberFormatException ignored) {}
                    }
                    return true;
                }
                if (request.isForMainFrame() && view.getUrl() != null && isBabyTime(Uri.parse(view.getUrl()))) {
                    if ("babytime://reminders".equals(target.toString())) {
                        if (request.hasGesture()) configureReminders();
                        return true;
                    }
                    if ("babytime://refresh-reminders".equals(target.toString())) {
                        ReminderSync.refresh(MainActivity.this);
                        return true;
                    }
                }
                if (isBabyTime(target)) return false;
                if (request.isForMainFrame() && ("https".equals(target.getScheme()) || "http".equals(target.getScheme()))) {
                    try {
                        startActivity(new Intent(Intent.ACTION_VIEW, target));
                    } catch (ActivityNotFoundException ex) {
                        showMessage(R.string.no_app_for_link);
                    }
                }
                return true;
            }

            @Override public void onPageFinished(WebView view, String url) {
                if (view.getUrl() == null || !view.getUrl().equals(url)) return;
                Uri page = Uri.parse(url);
                if (!isBabyTime(page)) return;
                if ("/inloggen".equals(page.getPath())) {
                    FeedingNotification.clear(MainActivity.this);
                    if (ReminderSync.subscribed(MainActivity.this)) ReminderSync.disable(MainActivity.this);
                    browserSignIn.offerOnce();
                } else {
                    if ("/voeding".equals(page.getPath()) || "/herinneringen".equals(page.getPath())) notificationDestination = null;
                    browserSignIn.websiteSignedIn();
                    view.evaluateJavascript("document.documentElement.classList.add('babytime-notifications','babytime-reminders')", null);
                    FeedingNotification.refresh(MainActivity.this, () -> true, null);
                }
            }

            @Override public void onPageStarted(WebView view, String url, android.graphics.Bitmap icon) {
                offline.setVisibility(View.GONE);
            }

            @Override public void onReceivedError(WebView view, WebResourceRequest request, WebResourceError error) {
                if (!request.isForMainFrame() || !isBabyTime(request.getUrl())) return;
                failedUrl = request.getUrl().toString();
                offline.setVisibility(View.VISIBLE);
            }
        });

        website.setWebChromeClient(new WebChromeClient() {
            @Override public boolean onShowFileChooser(WebView view, ValueCallback<Uri[]> callback,
                                                      FileChooserParams params) {
                if (pendingFile != null) pendingFile.onReceiveValue(null);
                pendingFile = callback;
                try {
                    startActivityForResult(params.createIntent(), PICK_FILE);
                } catch (ActivityNotFoundException ex) {
                    pendingFile = null;
                    callback.onReceiveValue(null);
                    showMessage(R.string.no_file_picker);
                }
                return true;
            }
        });
        website.setDownloadListener(this::download);
    }

    private void download(String url, String agent, String disposition, String mime, long length) {
        Uri target = Uri.parse(url);
        if (!isBabyTime(target)) return;
        String rawName = URLUtil.guessFileName(url, disposition, mime);
        String name = rawName.replace('/', '_').replace((char) 92, '_').replaceAll("\\p{Cntrl}", "_");
        if (name.trim().isEmpty() || ".".equals(name) || "..".equals(name)) name = "BabyTime-download";

        DownloadManager manager = getSystemService(DownloadManager.class);
        if (manager == null) {
            showMessage(R.string.download_failed);
            return;
        }

        DownloadManager.Request request = new DownloadManager.Request(target);
        String cookie = CookieManager.getInstance().getCookie(url);
        if (cookie != null && !cookie.isEmpty()) request.addRequestHeader("Cookie", cookie);
        if (agent != null && !agent.isEmpty()) request.addRequestHeader("User-Agent", agent);
        if (mime != null && !mime.isEmpty()) request.setMimeType(mime);
        request.setTitle(name);
        request.setDestinationInExternalPublicDir(Environment.DIRECTORY_DOWNLOADS, name);
        request.setNotificationVisibility(DownloadManager.Request.VISIBILITY_VISIBLE_NOTIFY_COMPLETED);
        try {
            manager.enqueue(request);
            showMessage(R.string.download_started);
        } catch (IllegalArgumentException | IllegalStateException | SecurityException ex) {
            showMessage(R.string.download_failed);
        }
    }

    private static boolean isBabyTime(Uri url) {
        return "https".equals(url.getScheme()) && HOST.equalsIgnoreCase(url.getHost())
            && (url.getPort() == -1 || url.getPort() == 443) && url.getUserInfo() == null;
    }

    private void createOfflineView() {
        offline = new LinearLayout(this);
        offline.setOrientation(LinearLayout.VERTICAL);
        offline.setGravity(Gravity.CENTER);
        offline.setBackgroundColor(getColor(R.color.app_background));
        offline.setVisibility(View.GONE);
        ImageView logo = new ImageView(this);
        logo.setImageResource(R.drawable.babytime_logo);
        offline.addView(logo, new LinearLayout.LayoutParams(dp(215), dp(64)));
        TextView message = new TextView(this);
        message.setText(R.string.offline);
        message.setTextSize(16);
        message.setPadding(0, dp(12), 0, dp(12));
        offline.addView(message);
        Button retry = new Button(this);
        retry.setText(R.string.retry);
        retry.setOnClickListener(view -> website.loadUrl(failedUrl));
        offline.addView(retry);
    }

    @SuppressWarnings("deprecation")
    @Override protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode == PICK_FILE && pendingFile != null) {
            pendingFile.onReceiveValue(WebChromeClient.FileChooserParams.parseResult(resultCode, data));
            pendingFile = null;
        }
    }

    private void configureReminders() {
        AlertDialog.Builder dialog = new AlertDialog.Builder(this).setTitle(R.string.reminders)
            .setNegativeButton(android.R.string.cancel, null);
        if (!ReminderSync.subscribed(this)) {
            dialog.setMessage(R.string.reminder_setup)
                .setPositiveButton(R.string.feeding_notification_enable, (d, w) -> {
                    if (Build.VERSION.SDK_INT >= 33 && checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS)
                            != PackageManager.PERMISSION_GRANTED)
                        requestPermissions(new String[] { Manifest.permission.POST_NOTIFICATIONS }, REMINDER_PERMISSION);
                    else activateReminders();
                });
        } else {
            long last = ReminderSync.lastSync(this);
            String time = last == 0 ? getString(R.string.reminder_pending)
                : java.text.DateFormat.getDateTimeInstance(java.text.DateFormat.SHORT, java.text.DateFormat.SHORT)
                    .format(new java.util.Date(last));
            dialog.setMessage(getString(R.string.reminder_active) + " · " + time)
                .setNeutralButton(R.string.feeding_notification_disable, (d, w) -> ReminderSync.disable(this));
            if (!ReminderAlarm.enabled(this) || !ReminderAlarm.exact(this))
                dialog.setPositiveButton(R.string.reminder_settings, (d, w) -> activateReminders());
            else dialog.setPositiveButton(android.R.string.ok, null);
        }
        dialog.show();
    }

    private void activateReminders() {
        if (!ReminderAlarm.enabled(this)) {
            new AlertDialog.Builder(this).setMessage(R.string.feeding_notification_blocked)
                .setNegativeButton(android.R.string.cancel, null)
                .setPositiveButton(R.string.reminder_settings, (d, w) ->
                    startActivity(new Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS)
                        .putExtra(Settings.EXTRA_APP_PACKAGE, getPackageName()))).show();
            return;
        }
        ReminderSync.enable(this);
        if (!ReminderAlarm.exact(this)) {
            new AlertDialog.Builder(this).setMessage(R.string.reminder_exact)
                .setNegativeButton(android.R.string.cancel, null)
                .setPositiveButton(R.string.reminder_settings, (d, w) -> {
                    Intent settings = new Intent(Settings.ACTION_REQUEST_SCHEDULE_EXACT_ALARM,
                        Uri.parse("package:" + getPackageName()));
                    try { startActivity(settings); }
                    catch (ActivityNotFoundException ex) { showMessage(R.string.reminder_exact); }
                }).show();
        } else showMessage(R.string.reminder_pending);
    }

    private void configureFeedingNotification(int baby) {
        int selected = FeedingNotification.selectedBaby(this);
        AlertDialog.Builder dialog = new AlertDialog.Builder(this)
            .setTitle(R.string.feeding_notification_settings)
            .setNegativeButton(android.R.string.cancel, null);
        if (selected == baby) {
            dialog.setPositiveButton(R.string.feeding_notification_disable, (view, which) -> FeedingNotification.disable(this));
        } else {
            dialog.setPositiveButton(R.string.feeding_notification_enable, (view, which) -> enableFeedingNotification(baby));
            if (selected > 0)
                dialog.setNeutralButton(R.string.feeding_notification_disable, (view, which) -> FeedingNotification.disable(this));
        }
        dialog.show();
    }

    private void enableFeedingNotification(int baby) {
        notificationBaby = baby;
        if (Build.VERSION.SDK_INT >= 33
                && checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED) {
            requestPermissions(new String[] { Manifest.permission.POST_NOTIFICATIONS }, NOTIFICATION_PERMISSION);
        } else if (FeedingNotification.canShow(this)) {
            FeedingNotification.enable(this, baby);
            notificationBaby = 0;
        } else {
            showFeedingNotificationSettings();
        }
    }

    private void showFeedingNotificationSettings() {
        new AlertDialog.Builder(this).setMessage(R.string.feeding_notification_blocked)
            .setNegativeButton(android.R.string.cancel, (view, which) -> notificationBaby = 0)
            .setOnCancelListener(view -> notificationBaby = 0)
            .setPositiveButton(R.string.feeding_notification_permissions, (view, which) ->
                startActivity(new Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS)
                    .putExtra(Settings.EXTRA_APP_PACKAGE, getPackageName())))
            .show();
    }

    @Override public void onRequestPermissionsResult(int requestCode, String[] permissions, int[] results) {
        super.onRequestPermissionsResult(requestCode, permissions, results);
        if (requestCode == REMINDER_PERMISSION) { activateReminders(); return; }
        if (requestCode != NOTIFICATION_PERMISSION || notificationBaby <= 0) return;
        if (results.length > 0 && results[0] == PackageManager.PERMISSION_GRANTED) {
            FeedingNotification.enable(this, notificationBaby);
            notificationBaby = 0;
        } else {
            showFeedingNotificationSettings();
        }
    }

    private static String notificationTarget(Intent intent) {
        if (intent != null && ReminderSync.OPEN.equals(intent.getAction())) return "https://" + HOST + "/herinneringen";
        if (intent == null || !FeedingNotification.OPEN.equals(intent.getAction())) return null;
        int baby = intent.getIntExtra(FeedingNotification.BABY, 0);
        return "https://" + HOST + "/voeding" + (baby > 0 ? "?baby=" + baby : "");
    }

    @Override protected void onSaveInstanceState(Bundle state) {
        website.saveState(state);
        state.putString("notification_destination", notificationDestination);
        state.putInt(FeedingNotification.BABY, notificationBaby);
        super.onSaveInstanceState(state);
    }

    @Override protected void onResume() {
        super.onResume();
        if (browserSignIn != null) browserSignIn.resume();
        if (notificationBaby > 0 && FeedingNotification.canShow(this)) {
            FeedingNotification.enable(this, notificationBaby);
            notificationBaby = 0;
        }
        ReminderSync.schedule(this);
        FeedingNotification.schedule(this);
        main.removeCallbacks(refreshFeeding);
        main.post(refreshFeeding);
    }

    @Override protected void onNewIntent(Intent intent) {
        super.onNewIntent(intent);
        String destination = notificationTarget(intent);
        if (destination != null) {
            if (!destination.equals(website.getUrl())) {
                notificationDestination = destination;
                website.loadUrl(destination);
            }
            return;
        }
        if (Intent.ACTION_VIEW.equals(intent.getAction()) && intent.getData() != null &&
            "babytime://browser-auth".equals(intent.getData().toString()))
            browserSignIn.resume();
    }

    @Override protected void onDestroy() {
        if (browserSignIn != null) browserSignIn.close();
        if (pendingFile != null) pendingFile.onReceiveValue(null);
        super.onDestroy();
    }

    @Override protected void onPause() {
        main.removeCallbacks(refreshFeeding);
        CookieManager.getInstance().flush();
        ReminderSync.refresh(this);
        FeedingNotification.refresh(this, () -> true, null);
        super.onPause();
    }

    @Override public void onBackPressed() {
        goBack();
    }

    private void goBack() {
        if (website.canGoBack()) website.goBack();
        else finish();
    }

    private void showMessage(int message) {
        Toast.makeText(this, message, Toast.LENGTH_SHORT).show();
    }

    private int dp(int size) {
        return Math.round(size * getResources().getDisplayMetrics().density);
    }

    private static FrameLayout.LayoutParams fullSize() {
        return new FrameLayout.LayoutParams(FrameLayout.LayoutParams.MATCH_PARENT, FrameLayout.LayoutParams.MATCH_PARENT);
    }
}
