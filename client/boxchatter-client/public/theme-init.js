(function () {
  try {
    var scheme = window.localStorage.getItem('mantine-color-scheme-value');
    if (scheme === 'dark' || scheme === 'light') {
      document.documentElement.setAttribute('data-mantine-color-scheme', scheme);
    }
  } catch (e) {}
})();
