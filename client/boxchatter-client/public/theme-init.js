(function () {
  try {
    var scheme = window.localStorage.getItem('mantine-color-scheme-value');
    var resolved = scheme === 'dark' || scheme === 'light'
      ? scheme
      : window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches
        ? 'dark'
        : 'light';

    if (scheme === 'dark' || scheme === 'light') {
      document.documentElement.setAttribute('data-mantine-color-scheme', scheme);
    }
    document.documentElement.style.colorScheme = resolved;

    var color = resolved === 'dark' ? '#242424' : '#ffffff';
    var meta = document.getElementById('app-theme-color') || document.querySelector('meta[name="theme-color"]');
    if (meta) {
      meta.setAttribute('content', color);
    }
    var statusMeta = document.querySelector('meta[name="apple-mobile-web-app-status-bar-style"]');
    if (statusMeta) {
      statusMeta.setAttribute('content', resolved === 'dark' ? 'black' : 'default');
    }
  } catch (e) {}
})();
