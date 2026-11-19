window.sirarCharts = (() => {
    const series = {
        light: ['#2a78d6', '#eb6834', '#1baf7a', '#eda100', '#e87ba4', '#008300', '#6250d6', '#e34948'],
        dark: ['#3987e5', '#d95926', '#199e70', '#c98500', '#d55181', '#0ca30c', '#9085e9', '#e66767']
    };

    const isDark = () => document.documentElement.getAttribute('data-bs-theme') === 'dark';

    const seriesColor = (index) => (isDark() ? series.dark : series.light)[index % 8];

    const baseOptions = () => {
        const palette = window.sirarApi.palette();
        return {
            responsive: true,
            maintainAspectRatio: false,
            interaction: { mode: 'nearest', intersect: false },
            plugins: {
                legend: {
                    labels: { color: palette.text, font: { family: 'Saira' }, usePointStyle: true, boxWidth: 8 }
                },
                tooltip: {
                    backgroundColor: palette.card,
                    titleColor: palette.text,
                    bodyColor: palette.text,
                    borderColor: palette.border,
                    borderWidth: 1,
                    padding: 10,
                    titleFont: { family: 'Saira', weight: '600' },
                    bodyFont: { family: 'Saira' }
                }
            },
            scales: {
                x: {
                    ticks: { color: palette.muted, font: { family: 'Saira', size: 11 } },
                    grid: { color: palette.border, drawTicks: false },
                    border: { color: palette.border }
                },
                y: {
                    ticks: { color: palette.muted, font: { family: 'Saira', size: 11 } },
                    grid: { color: palette.border, drawTicks: false },
                    border: { display: false }
                }
            }
        };
    };

    // rebuild charts when theme changes
    const registry = [];
    const create = (canvas, buildConfig) => {
        const existing = registry.find((entry) => entry.canvas === canvas);
        if (existing) {
            existing.chart.destroy();
            existing.buildConfig = buildConfig;
            existing.chart = new window.Chart(canvas, buildConfig());
            return existing.chart;
        }

        const entry = { canvas, buildConfig, chart: new window.Chart(canvas, buildConfig()) };
        registry.push(entry);
        return entry.chart;
    };

    document.addEventListener('sirar:theme-changed', () => {
        registry.forEach((entry) => {
            entry.chart.destroy();
            entry.chart = new window.Chart(entry.canvas, entry.buildConfig());
        });
    });

    return { create, baseOptions, seriesColor };
})();
