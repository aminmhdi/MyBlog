// Admin statistics charts. Colors: validated categorical slots 1-3 (blue, orange, aqua); tables carry the same data.
(function () {
    const el = document.getElementById('stats-data');
    if (!el || !window.Chart) return;
    const data = JSON.parse(el.textContent);
    const [blue, orange, aqua] = ['#257de0', '#f47230', '#00b894'];

    Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;
    Chart.defaults.color = '#666666';
    Chart.defaults.borderColor = '#e7e7e7';
    Chart.defaults.maintainAspectRatio = false;
    Chart.defaults.plugins.legend.labels.boxWidth = 12;

    const axes = (stacked) => ({
        x: { stacked, grid: { display: false }, ticks: { maxTicksLimit: 10, autoSkip: true } },
        y: { stacked, beginAtZero: true, ticks: { precision: 0 }, border: { display: false } },
    });
    const bar = (label, values, color) => ({
        label, data: values, backgroundColor: color, borderRadius: 4, borderSkipped: 'start',
        borderColor: '#ffffff', borderWidth: 1, maxBarThickness: 24,
    });

    new Chart(document.getElementById('chart-visits'), {
        type: 'line',
        data: {
            labels: data.labels,
            datasets: [
                { label: 'Page views', data: data.views, borderColor: blue, backgroundColor: blue, borderWidth: 2, pointRadius: 0, pointHoverRadius: 5, tension: 0.25 },
                { label: 'Unique visitors', data: data.unique, borderColor: orange, backgroundColor: orange, borderWidth: 2, pointRadius: 0, pointHoverRadius: 5, tension: 0.25 },
            ],
        },
        options: { interaction: { mode: 'index', intersect: false }, scales: axes(false) },
    });

    new Chart(document.getElementById('chart-signups'), {
        type: 'bar',
        data: { labels: data.labels, datasets: [bar('Sign-ups', data.signUps, blue)] },
        options: { plugins: { legend: { display: false } }, interaction: { mode: 'index', intersect: false }, scales: axes(false) },
    });

    new Chart(document.getElementById('chart-engagement'), {
        type: 'bar',
        data: {
            labels: data.labels,
            datasets: [bar('Comments', data.comments, blue), bar('Reactions', data.reactions, orange), bar('Ratings', data.ratings, aqua)],
        },
        options: { interaction: { mode: 'index', intersect: false }, scales: axes(true) },
    });
})();
