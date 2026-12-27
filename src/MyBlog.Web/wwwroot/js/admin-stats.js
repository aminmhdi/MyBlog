// Dashboard charts. Colors: validated categorical slots 1-3 (blue, orange, aqua); the daily table carries the same data.
function drawCharts() {
    const el = document.getElementById('stats-data');
    if (!el || !window.Chart) return;
    const data = JSON.parse(el.textContent);
    const css = getComputedStyle(document.documentElement);
    const [blue, orange, aqua, text, muted, grid, surface] =
        ['--chart-1', '--chart-2', '--chart-3', '--navy', '--slate', '--line', '--surface'].map((name) => css.getPropertyValue(name).trim());
    Object.values(Chart.instances).forEach((chart) => chart.destroy());

    Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;
    Chart.defaults.font.size = 13;
    Chart.defaults.color = muted;
    Chart.defaults.borderColor = grid;
    Chart.defaults.maintainAspectRatio = false;
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) Chart.defaults.animation = false;
    Chart.defaults.plugins.legend.align = 'start';
    Chart.defaults.plugins.legend.labels.boxWidth = 12;
    Object.assign(Chart.defaults.plugins.tooltip, { backgroundColor: text, titleColor: surface, bodyColor: surface });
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
        borderColor: surface, borderWidth: 1, maxBarThickness: 24,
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
}
document.fonts.ready.then(drawCharts); // canvas text is drawn once, so wait for the web font
document.addEventListener('themechange', drawCharts);
