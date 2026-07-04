/**
 * mediSourceCulture — JS helpers for Blazor WASM localization.
 *
 * Called from Program.cs (before host.RunAsync) and from CultureService.cs.
 * Also runs immediately on page load to apply the saved direction & language
 * to <html> BEFORE Blazor boots, preventing any flash of wrong direction.
 */
window.mediSourceCulture = {
    storageKey: 'medisource-culture',

    /** Read the saved culture (or fall back to browser preference / 'en-US'). */
    get: function () {
        return localStorage.getItem(this.storageKey)
            || (navigator.language.startsWith('ar') ? 'ar-SA' : 'en-US');
    },

    /** Persist the new culture key to localStorage. */
    set: function (cultureName) {
        localStorage.setItem(this.storageKey, cultureName);
    },

    /** Apply lang + dir attributes to <html> and reload. */
    applyAndReload: function (cultureName) {
        this.set(cultureName);
        location.reload();
    }
};

// ── Run immediately on script load ──────────────────────────────────────────
// This fires BEFORE Blazor starts, so the page renders in the correct direction
// without a flash of LTR content on RTL pages.
(function () {
    var saved = localStorage.getItem('medisource-culture')
        || (navigator.language.startsWith('ar') ? 'ar-SA' : 'en-US');
    var isRtl = saved.startsWith('ar');
    document.documentElement.lang = isRtl ? 'ar' : 'en';
    document.documentElement.dir  = isRtl ? 'rtl' : 'ltr';
})();
