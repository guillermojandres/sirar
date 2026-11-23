(() => {
    const root = document.querySelector('[data-indicators]');
    if (!root || !window.Chart) return;

    const api = window.sirarApi;
    const charts = window.sirarCharts;

    const fail = (selector, error) => {
        const target = root.querySelector(selector);
        if (target) target.innerHTML = `<div class="cs-empty"><i class="bi bi-bar-chart"></i><div class="cs-empty-title">Sin datos</div>${api.escapeHtml(error.message)}</div>`;
    };

    const renderTable = (selector, headers, rows) => {
        const target = root.querySelector(selector);
        if (!target) return;
        target.innerHTML = `
            <div class="cs-table-wrap"><table class="table cs-table">
                <thead><tr>${headers.map((h, i) => `<th class="${i > 1 ? 'text-end' : ''}">${h}</th>`).join('')}</tr></thead>
                <tbody>${rows.map((r) => `<tr>${r.map((c, i) => `<td class="${i > 1 ? 'text-end tabular' : ''}">${api.escapeHtml(c)}</td>`).join('')}</tr>`).join('')}</tbody>
            </table></div>`;
    };

    const loadAll = () => {
        // report 1: approval rate per module
        api.get('/api/reportes/tasa-aprobacion').then((rows) => {
            if (!rows.length) throw new Error('Sin hechos en el Data Warehouse.');
            const sorted = [...rows].sort((a, b) => a.approvalRate - b.approvalRate);
            const canvas = root.querySelector('#approvalChart');
            canvas.parentElement.style.height = `${Math.max(320, sorted.length * 22)}px`;
            charts.create(canvas, () => {
                const palette = api.palette();
                const options = charts.baseOptions();
                options.indexAxis = 'y';
                options.plugins.legend.display = false;
                options.interaction = { mode: 'index', axis: 'y', intersect: false };
                options.plugins.tooltip.callbacks = {
                    title: (items) => `${sorted[items[0].dataIndex].code} · ${sorted[items[0].dataIndex].name}`,
                    label: (item) => {
                        const row = sorted[item.dataIndex];
                        return ` Aprobación ${row.approvalRate}% · ${row.approved} de ${row.total}`;
                    }
                };
                options.scales.x.max = 100;
                options.scales.x.ticks.callback = (value) => `${value}%`;
                options.scales.y.grid.display = false;
                return {
                    type: 'bar',
                    data: {
                        labels: sorted.map((r) => r.code),
                        datasets: [{
                            data: sorted.map((r) => r.approvalRate),
                            backgroundColor: palette.primary,
                            borderRadius: 4,
                            borderSkipped: 'start',
                            barThickness: 12
                        }]
                    },
                    options
                };
            });
            renderTable('#approvalTable', ['Código', 'Módulo', 'Inscritos', 'Aprobados', 'Reprobados', 'Tasa %'],
                rows.map((r) => [r.code, r.name, r.total, r.approved, r.failed, r.approvalRate]));
        }).catch((error) => fail('#approvalChartWrap', error));

        // report 2: cohort average over time
        api.get('/api/reportes/promedio-cohorte').then((rows) => {
            if (!rows.length) throw new Error('Sin hechos en el Data Warehouse.');
            const cycles = [...new Set(rows.map((r) => r.cycleCode))].sort();
            const cohorts = [...new Set(rows.map((r) => r.cohort))].sort();
            charts.create(root.querySelector('#cohortChart'), () => {
                const options = charts.baseOptions();
                options.interaction = { mode: 'index', intersect: false };
                options.scales.y.suggestedMin = 5;
                options.scales.y.suggestedMax = 10;
                options.plugins.tooltip.callbacks = { label: (item) => ` Cohorte ${item.dataset.label}: ${item.formattedValue}` };
                return {
                    type: 'line',
                    data: {
                        labels: cycles,
                        datasets: cohorts.map((cohort, index) => ({
                            label: String(cohort),
                            data: cycles.map((cycle) => rows.find((r) => r.cohort === cohort && r.cycleCode === cycle)?.average ?? null),
                            borderColor: charts.seriesColor(index),
                            backgroundColor: charts.seriesColor(index),
                            borderWidth: 2,
                            pointRadius: 4,
                            pointHoverRadius: 6,
                            spanGaps: true,
                            tension: 0.25
                        }))
                    },
                    options
                };
            });
            renderTable('#cohortTable', ['Cohorte', 'Ciclo', 'Registros', 'Promedio'],
                rows.map((r) => [r.cohort, r.cycleCode, r.total, r.average]));
        }).catch((error) => fail('#cohortChartWrap', error));

        // report 3: bottlenecks
        api.get('/api/reportes/cuellos-botella').then((rows) => {
            const body = root.querySelector('#bottleneckBody');
            if (!rows.length) {
                body.innerHTML = '<tr><td colspan="6"><div class="cs-empty"><i class="bi bi-funnel"></i><div class="cs-empty-title">Sin cuellos de botella</div>Ningún módulo supera los umbrales.</div></td></tr>';
                return;
            }

            const maxScore = Math.max(...rows.map((r) => r.score)) || 1;
            body.innerHTML = rows.map((r, index) => `
                <tr>
                    <td class="queue-position d-none d-sm-table-cell">${index + 1}</td>
                    <td><div class="module-code">${api.escapeHtml(r.code)}</div><div class="fw-semibold">${api.escapeHtml(r.name)}</div></td>
                    <td class="text-end tabular d-none d-sm-table-cell">${r.dependents}</td>
                    <td class="text-end tabular">${r.failureRate}%</td>
                    <td class="text-end tabular d-none d-md-table-cell">${r.total}</td>
                    <td class="cs-index-cell">
                        <div class="d-flex align-items-center gap-2">
                            <div class="cs-progress flex-grow-1 is-warning"><span style="width:${(r.score / maxScore) * 100}%"></span></div>
                            <span class="tabular small">${r.score}</span>
                        </div>
                    </td>
                </tr>`).join('');
        }).catch((error) => fail('#bottleneckWrap', error));

        // nosql: activity per module
        api.get('/api/reportes/actividad-modulos').then((rows) => {
            const body = root.querySelector('#activityBody');
            body.innerHTML = rows.slice(0, 10).map((r) => `
                <tr>
                    <td class="font-mono">${api.escapeHtml(r.moduleKey)}</td>
                    <td class="text-end tabular">${r.events.toLocaleString('es-SV')}</td>
                    <td class="text-end tabular d-none d-sm-table-cell">${r.minutes.toLocaleString('es-SV')}</td>
                    <td class="text-end tabular">${r.averageMinutes} min</td>
                </tr>`).join('');
        }).catch((error) => fail('#activityWrap', error));
    };

    loadAll();
    // imported data refreshes every indicator
    document.addEventListener('sirar:import-completed', loadAll);
})();
