// Post suggestions under the header search box. Without them the box is a plain form that opens the results page.
(function () {
    const input = document.getElementById('search-input');
    const list = document.getElementById('search-suggestions');
    const status = document.getElementById('search-status');
    if (!input) return;
    let timer, request;
    let active = 0; // 0 is the box itself, 1 the first suggestion

    const links = () => list.querySelectorAll('a');

    function select(index) {
        active = index;
        links().forEach((link, i) => link.setAttribute('aria-selected', i === index - 1));
        const link = links()[index - 1];
        if (link) input.setAttribute('aria-activedescendant', link.id);
        else input.removeAttribute('aria-activedescendant');
    }

    function cancel() {
        clearTimeout(timer);
        request?.abort();
    }

    function close() {
        cancel();
        select(0);
        list.classList.remove('show');
        input.setAttribute('aria-expanded', 'false');
        status.textContent = '';
    }

    async function suggest() {
        cancel();
        const { signal } = request = new AbortController();
        try {
            const res = await fetch(`${input.form.action}?handler=Suggest&q=${encodeURIComponent(input.value.trim())}`, { signal });
            if (!res.ok) throw new Error(res.statusText);
            list.innerHTML = await res.text();
            select(0);
            list.classList.add('show');
            input.setAttribute('aria-expanded', 'true');
            status.textContent = links().length ? `Suggestions: ${links().length - 1}` : 'No matching posts';
        } catch {
            if (!signal.aborted) close(); // Enter still opens the results page
        }
    }

    input.addEventListener('input', () => {
        if (input.value.trim().length < 2) return close();
        cancel();
        select(0);
        timer = setTimeout(suggest, 200);
    });

    input.addEventListener('keydown', (e) => {
        if (e.isComposing) return;
        const open = list.classList.contains('show');
        const step = { ArrowDown: 1, ArrowUp: -1 }[e.key];
        if (step && open) {
            const stops = links().length + 1;
            select((active + step + stops) % stops);
        } else if (step && input.value.trim().length >= 2) suggest();
        else if (e.key === 'Enter' && active) links()[active - 1].click();
        else if (e.key === 'Escape' && open) {
            e.stopPropagation(); // the first Escape closes the list, not the phone menu around it
            close();
        }
        else return;
        e.preventDefault();
    });

    input.addEventListener('blur', close);
    list.addEventListener('mousedown', (e) => e.preventDefault()); // keeps focus in the box, so blur doesn't close the list before the click
    window.addEventListener('pagehide', close); // otherwise the Back button can show the page with the list still open
})();
