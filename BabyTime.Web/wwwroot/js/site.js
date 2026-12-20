// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

window.babyTime = {
  copyText: async (text) => {
    if (navigator.clipboard && window.isSecureContext) {
      await navigator.clipboard.writeText(text);
      return;
    }

    const textarea = document.createElement("textarea");
    textarea.value = text;
    textarea.style.position = "fixed";
    textarea.style.left = "-9999px";
    document.body.appendChild(textarea);
    textarea.focus();
    textarea.select();
    document.execCommand("copy");
    textarea.remove();
  }
};

// Reload directly when a disconnected Blazor session cannot handle button events.
document.addEventListener("click", (event) => {
  if (event.target instanceof Element && event.target.closest("[data-reconnect-refresh]"))
    window.location.reload();
});

// The active side can change through a timer action, another device, or navigation.
if (navigator.wakeLock) {
  let requested = false;
  let requesting = false;
  let lock = null;

  const updateFeedingScreenLock = async () => {
    const running = document.querySelector('[data-feeding-timer-running="true"]');
    const keepAwake = document.visibilityState === "visible" && running !== null;
    if (keepAwake === requested) return;
    requested = keepAwake;

    if (!requested) {
      const current = lock;
      lock = null;
      if (current && !current.released) await current.release().catch(() => {});
      return;
    }

    if (requesting) return;
    requesting = true;
    try {
      const acquired = await navigator.wakeLock.request("screen");
      if (requested) lock = acquired;
      else await acquired.release();
    } catch {
      // The browser may deny a wake lock when the screen cannot be kept on.
    } finally {
      requesting = false;
    }
  };

  new MutationObserver(updateFeedingScreenLock).observe(document.documentElement, {
    attributes: true,
    attributeFilter: ["data-feeding-timer-running"],
    childList: true,
    subtree: true
  });
  document.addEventListener("visibilitychange", updateFeedingScreenLock);
  updateFeedingScreenLock();
}

window.babyTimeReminderChanged = () => {
    if (document.documentElement.classList.contains("babytime-reminders")) {
        window.location.href = "babytime://refresh-reminders";
    }
};
