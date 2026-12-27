// Dashboard charts. Colors: validated categorical slots 1-3 (blue, orange, aqua); the daily table carries the same data.
document.fonts.ready.then(function () { // canvas text is drawn once, so wait for the web font
    const el = document.getElementById('stats-data');
    if (!el || !window.Chart) return;
    const data = JSON.parse(el.textContent);
    const [blue, orange, aqua] = ['#3d55d6', '#f47230', '#00b894'];

    Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;
    Chart.defaults.font.size = 13;
    Chart.defaults.color = '#52687c';
    Chart.defaults.borderColor = '#e6ebf0';
    Chart.defaults.maintainAspectRatio = false;
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) Chart.defaults.animation = false;
    Chart.defaults.plugins.legend.align = 'start';
    Chart.defaults.plugins.legend.labels.boxWidth = 12;
    Chart.defaults.plugins.tooltip.backgroundColor = '#16203a';
    Chart.defaults.plugins.tooltip.padding = 10;

    const axes = (stacked) => ({
        x: { stacked, grid: { display: false }, ticks: { maxTicksLimit: 10, autoSkip: true, maxRotation: 0 } },
        y: { stacked, beginAtZero: true, ticks: { precision: 0, maxTicksLimit: 6 }, border: { display: false } },
    });
    const line = (label, values, color) => ({
        label, data: values, borderColor: color, backgroundColor: color, borderWidth: 2, tension: 0.25,
        pointRadius: values.length === 1 ? 4 : 0, pointHoverRadius: 5, // one day has no line to draw, so show its point
    });
    const bar = (label, values, color) => ({
        label, data: values, backgroundColor: color, borderRadius: 4, borderSkipped: 'start',
        borderColor: '#ffffff', borderWidth: 1, maxBarThickness: 24,
    });

    new Chart(document.getElementById('chart-visits'), {
        type: 'line',
        data: { labels: data.labels, datasets: [line('Page views', data.views, blue), line('Unique visitors', data.unique, orange)] },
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
});
