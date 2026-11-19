(() => {
    const root = document.querySelector('[data-benchmark]');
    if (!root || !window.Chart) return;

    const api = window.sirarApi;
    const charts = window.sirarCharts;
    const button = root.querySelector('[data-benchmark-run]');
    const body = root.querySelector('#benchmarkBody');
    const status = root.querySelector('[data-benchmark-status]');

    const render = (rows) => {
        const sizes = [...new Set(rows.map((r) => r.size))];
        const algorithms = [...new Set(rows.map((r) => r.algorithm))];

        body.innerHTML = algorithms.map((name) => {
            const cells = sizes.map((size) => rows.find((r) => r.algorithm === name && r.size === size)?.milliseconds ?? '—');
            const complexity = rows.find((r) => r.algorithm === name).complexity;
            return `<tr><td class="fw-semibold">${api.escapeHtml(name)}</td><td class="font-mono">${complexity}</td>${cells.map((c) => `<td class="text-end tabular">${c}</td>`).join('')}</tr>`;
        }).join('');
        root.querySelector('#benchmarkHead').innerHTML = `<tr><th>Algoritmo</th><th>Complejidad</th>${sizes.map((s) => `<th class="text-end">n = ${s.toLocaleString('es-SV')} (ms)</th>`).join('')}</tr>`;

        charts.create(root.querySelector('#benchmarkChart'), () => {
            const options = charts.baseOptions();
            options.interaction = { mode: 'index', intersect: false };
            options.scales.y.type = 'logarithmic';
            options.scales.y.title = { display: true, text: 'ms (escala logarítmica)', color: api.palette().muted };
            options.scales.x.title = { display: true, text: 'Elementos (n)', color: api.palette().muted };
            options.plugins.tooltip.callbacks = { label: (item) => ` ${item.dataset.label}: ${item.raw} ms` };
            return {
                type: 'line',
                data: {
                    labels: sizes.map((s) => s.toLocaleString('es-SV')),
                    datasets: algorithms.map((name, index) => ({
                        label: name,
                        data: sizes.map((size) => Math.max(0.001, rows.find((r) => r.algorithm === name && r.size === size)?.milliseconds ?? 0)),
                        borderColor: charts.seriesColor(index),
                        backgroundColor: charts.seriesColor(index),
                        borderWidth: 2,
                        pointRadius: 4,
                        pointHoverRadius: 6
                    }))
                },
                options
            };
        });
    };

    const run = async () => {
        button.disabled = true;
        status.textContent = 'Ejecutando benchmark (Burbuja con 20,000 elementos puede tardar unos segundos)…';
        try {
            render(await api.get('/api/benchmark'));
            status.textContent = `Última ejecución: ${new Date().toLocaleTimeString('es-SV')}`;
        } catch (error) {
            status.textContent = error.message;
        } finally {
            button.disabled = false;
        }
    };

    button.addEventListener('click', run);
})();
