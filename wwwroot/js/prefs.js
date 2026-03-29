// Lightweight localStorage helpers for small UX defaults.
// Not a notification system or cross-device sync.

(function () {
  const ns = "nytrova:prefs:";

  function safeParse(json) {
    try {
      return JSON.parse(json);
    } catch {
      return null;
    }
  }

  window.nytrovaPrefs = {
    get: function (key) {
      try {
        const raw = window.localStorage.getItem(ns + key);
        if (!raw) return null;
        return safeParse(raw);
      } catch {
        return null;
      }
    },
    set: function (key, value) {
      try {
        window.localStorage.setItem(ns + key, JSON.stringify(value));
        return true;
      } catch {
        return false;
      }
    },
    remove: function (key) {
      try {
        window.localStorage.removeItem(ns + key);
        return true;
      } catch {
        return false;
      }
    },
  };
})();

