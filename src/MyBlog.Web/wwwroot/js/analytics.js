// Google Analytics, through Tag Manager. Nothing from Google loads until the reader accepts in _CookieBanner.cshtml.
(function () {
    const banner = document.getElementById('cookie-banner');
    const settings = document.getElementById('cookie-settings');
    let choice = null;
    try { choice = localStorage.getItem('analytics-consent'); } catch { /* storage blocked: ask on every page */ }

    function load() {
        window.dataLayer = window.dataLayer || [];
        window.gtag = function () { dataLayer.push(arguments); };
        // The banner only asks about statistics, so advertising use stays off.
        gtag('consent', 'default', { analytics_storage: 'granted', ad_storage: 'denied', ad_user_data: 'denied', ad_personalization: 'denied' });
        gtag('js', new Date());
        const script = document.createElement('script');
        script.async = true;
        script.src = 'https://www.googletagmanager.com/gtm.js?id=GTM-NZGR9SQF';
        document.head.append(script);
    }

    function removeCookies() {
        const host = location.hostname.split('.');
        for (const name of document.cookie.split('; ').map(c => c.split('=')[0]).filter(n => n.startsWith('_ga')))
            host.forEach((_, i) => // Google sets them on the parent domain, so try each level
                document.cookie = `${name}=; Max-Age=0; path=/; domain=${host.slice(i).join('.')}`);
    }

    if (choice === 'accepted') load(); else removeCookies();
    banner.hidden = choice !== null;
    settings.hidden = false;

    settings.addEventListener('click', () => {
        banner.hidden = false;
        banner.focus();
    });
    banner.addEventListener('click', (e) => {
        const button = e.target.closest('[data-consent]');
        if (!button) return;
        choice = button.dataset.consent;
        try { localStorage.setItem('analytics-consent', choice); } catch { /* the choice lasts until the page closes */ }
        banner.hidden = true;
        if (choice === 'accepted' && !window.gtag) load();
        if (choice === 'declined' && window.gtag) location.reload(); // a running tag can't be unloaded; the new page removes its cookies
    });
})();
