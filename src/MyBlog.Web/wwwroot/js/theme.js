// Light or dark for the whole site: the saved choice, otherwise the device setting. Loaded in <head> so a dark page never flashes white.
(function () {
    const root = document.documentElement;
    const device = matchMedia('(prefers-color-scheme: dark)');
    let saved = null;
    try { saved = localStorage.getItem('theme'); } catch { /* storage blocked: follow the device */ }

    function apply() {
        root.dataset.bsTheme = saved ?? (device.matches ? 'dark' : 'light');
        document.dispatchEvent(new Event('themechange')); // the dashboard charts redraw in the new colours
    }
    apply();
    device.addEventListener('change', apply);

    document.addEventListener('click', (e) => {
        if (!e.target.closest('#theme-toggle')) return;
        saved = root.dataset.bsTheme === 'dark' ? 'light' : 'dark';
        try { localStorage.setItem('theme', saved); } catch { /* the choice lasts until the page closes */ }
        apply();
    });
})();
