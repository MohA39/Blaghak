async function loadTranslations(lang) {
  try {
    const res = await fetch(`/lang/${lang}.json`);
    const t = await res.json();

    // Simple text replacements
    document.querySelectorAll("[data-i18n]").forEach((el) => {
      const key = el.getAttribute("data-i18n");
      const text = key.split(".").reduce((o, i) => (o ? o[i] : null), t);
      if (text) el.textContent = text;
    });

    // Lists (ul/ol) with array values
    document.querySelectorAll("[data-i18n-list]").forEach((el) => {
      const key = el.getAttribute("data-i18n-list");
      const arr = key.split(".").reduce((o, i) => (o ? o[i] : null), t);
      if (Array.isArray(arr)) {
        el.innerHTML = "";
        arr.forEach((item) => {
          const tag = "li";
          const li = document.createElement(tag);
          li.textContent = item;
          el.appendChild(li);
        });
      }
    });
    // Replace placeholders
    document.querySelectorAll("[data-i18n-placeholder]").forEach((el) => {
      const key = el.getAttribute("data-i18n-placeholder");
      const value = key.split(".").reduce((o, i) => (o ? o[i] : null), t);
      if (value !== undefined) {
        el.setAttribute("placeholder", value);
      }
    });

    // Handle cap-widget i18n attributes
    document.querySelectorAll("cap-widget").forEach((widget) => {
      Array.from(widget.attributes)
        .filter((attr) => attr.name.startsWith("data-cap-i18n-key-"))
        .forEach((attr) => {
          const targetAttr = attr.name.replace(
            "data-cap-i18n-key-",
            "data-cap-i18n-",
          );
          const key = attr.value; // always the stable key
          const value = key.split(".").reduce((o, i) => (o ? o[i] : null), t);
          if (value !== undefined) {
            widget.setAttribute(targetAttr, value);
          }
        });
    });

    // flip direction for Arabic
    if (lang === "ar") {
      document.documentElement.lang = "ar";
      document.documentElement.dir = "rtl";
    } else {
      document.documentElement.lang = "en";
      document.documentElement.dir = "ltr";
    }
  } catch (err) {
    console.error("Error loading translations:", err);
  }
}
document.addEventListener("DOMContentLoaded", () => {
  loadTranslations(
    document.getElementById("lang-toggle").checked ? "en" : "ar",
  ); 
});
