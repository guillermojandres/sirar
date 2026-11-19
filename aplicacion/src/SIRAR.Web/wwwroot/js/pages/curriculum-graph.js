(() => {
    const containers = document.querySelectorAll('[data-curriculum-graph]');
    if (!containers.length || !window.cytoscape) return;

    const api = window.sirarApi;
    const spacing = {
        compact: { column: 175, row: 88 },
        featured: { column: 250, row: 116 }
    };
    const trunkThreshold = 3;

    const stateColor = (palette, state) => ({
        Approved: palette.success,
        InProgress: palette.info,
        Pending: palette.accent,
        Available: palette.primary,
        Blocked: palette.outline
    }[state] ?? palette.outline);

    // malla layout: column per suggested cycle
    // one column per cycle; featured adds labels and more room
    const buildElements = (modules, edges, isFeatured) => {
        const { column, row } = isFeatured ? spacing.featured : spacing.compact;
        const rows = {};
        const names = {};
        const nodes = modules.map((module) => {
            const cycle = module.suggestedCycle;
            rows[cycle] = (rows[cycle] ?? 0) + 1;
            names[module.code] = module.name;
            const shortName = module.name.length > 34 ? `${module.name.slice(0, 32)}…` : module.name;
            return {
                group: 'nodes',
                data: { id: module.code, label: `${module.code}\n${shortName}`, name: module.name, cycle, state: module.state ?? 'Blocked' },
                position: { x: (cycle - 1) * column, y: (rows[cycle] - 1) * row }
            };
        });

        const labels = isFeatured
            ? Object.keys(rows).map((cycle) => ({
                group: 'nodes',
                classes: 'cycle-label',
                selectable: false,
                grabbable: false,
                data: { id: `cycle-${cycle}`, label: `CICLO ${cycle}` },
                position: { x: (cycle - 1) * column, y: -row * 0.7 }
            }))
            : [];

        const links = edges.map((edge) => ({ group: 'edges', data: { id: `${edge.from}->${edge.to}`, source: edge.from, target: edge.to } }));
        return { elements: [...labels, ...nodes, ...links], names };
    };

    const style = (palette, colored) => [
        {
            selector: 'node',
            style: {
                shape: 'round-rectangle',
                width: 150,
                height: 62,
                label: 'data(label)',
                'text-wrap': 'wrap',
                'text-max-width': 138,
                'font-family': 'Saira, sans-serif',
                'font-size': 12,
                'text-valign': 'center',
                color: palette.text,
                'background-color': palette.surfaceRaised,
                'border-width': (node) => (!colored && node.data('trunk') ? 3 : 2),
                'border-color': (node) => {
                    if (colored) return stateColor(palette, node.data('state'));
                    return node.data('trunk') ? palette.primary : palette.outline;
                }
            }
        },
        {
            selector: 'node.cycle-label',
            style: {
                shape: 'round-rectangle',
                width: 150,
                height: 26,
                'background-opacity': 0,
                'border-width': 0,
                color: palette.brandInk,
                'font-size': 12,
                'font-weight': 700,
                events: 'no'
            }
        },
        {
            selector: 'edge',
            style: {
                width: 1.5,
                'curve-style': 'bezier',
                'target-arrow-shape': 'triangle',
                'line-color': palette.outline,
                'target-arrow-color': palette.outline,
                opacity: 0.55
            }
        },
        { selector: '.faded', style: { opacity: 0.12 } },
        {
            selector: 'edge.highlight',
            style: { 'line-color': palette.primary, 'target-arrow-color': palette.primary, opacity: 1, width: 2.5, 'z-index': 10 }
        },
        {
            selector: 'node.highlight',
            style: { 'border-color': palette.primary, 'border-width': 3, opacity: 1 }
        },
        {
            selector: 'node.focus',
            style: { 'background-color': palette.primary, color: palette.onPrimary, 'border-color': palette.primary, 'border-width': 3 }
        }
    ];

    // detail panel for the selected module
    const renderDetails = (panel, node, names) => {
        if (!panel) return;
        if (!node) {
            panel.innerHTML = '';
            return;
        }

        const chip = (code) => `<button type="button" class="cs-chip rule-chip font-mono" data-graph-focus="${api.escapeHtml(code)}" title="${api.escapeHtml(names[code] ?? '')}">${api.escapeHtml(code)}</button>`;
        const direct = node.incomers('node').map((n) => n.id());
        const chain = node.predecessors('node').map((n) => n.id());
        const unlocks = node.outgoers('node').map((n) => n.id());
        const blocked = node.successors('node').map((n) => n.id());
        const isTrunk = blocked.length >= trunkThreshold;

        panel.innerHTML = `
            <div class="cs-eyebrow">Ciclo ${node.data('cycle')}</div>
            <div class="graph-detail-code font-mono">${api.escapeHtml(node.id())}</div>
            <h3 class="graph-detail-name">${api.escapeHtml(node.data('name'))}</h3>
            ${isTrunk ? '<span class="cs-chip risk-medium mb-3"><i class="bi bi-diagram-2" aria-hidden="true"></i>Módulo troncal</span>' : ''}
            <div class="graph-detail-stats">
                <div><div class="cs-stat-value">${chain.length}</div><div class="cs-stat-hint">en su cadena de prerrequisitos</div></div>
                <div><div class="cs-stat-value">${blocked.length}</div><div class="cs-stat-hint">módulos que bloquea</div></div>
            </div>
            <div class="graph-detail-section">
                <div class="form-label">Prerrequisitos directos</div>
                <div class="d-flex flex-wrap gap-1">${direct.length ? direct.map(chip).join('') : '<span class="text-muted small">Ninguno: módulo de entrada</span>'}</div>
            </div>
            <div class="graph-detail-section">
                <div class="form-label">Desbloquea directamente</div>
                <div class="d-flex flex-wrap gap-1">${unlocks.length ? unlocks.map(chip).join('') : '<span class="text-muted small">Ninguno: módulo terminal</span>'}</div>
            </div>`;
    };

    containers.forEach(async (container) => {
        try {
            const source = container.dataset.curriculumGraph;
            const data = await api.get(source);
            const colored = container.dataset.colored === 'true';
            const isFeatured = container.dataset.featured === 'true';
            const minHeight = Number(container.dataset.minHeight ?? 320);
            const scope = container.closest('[data-graph-scope]') ?? document;
            const panel = scope.querySelector('[data-graph-details]');
            const body = scope.querySelector('[data-graph-body]');

            const { elements, names } = buildElements(data.modules, data.edges, isFeatured);
            const cy = window.cytoscape({
                container,
                elements,
                layout: { name: 'preset', fit: true, padding: 32 },
                style: style(api.palette(), colored),
                wheelSensitivity: 0.25,
                minZoom: 0.2,
                maxZoom: 2.5
            });

            // trunk modules: many dependents
            cy.nodes().not('.cycle-label').forEach((node) => node.data('trunk', node.successors('node').length >= trunkThreshold));
            cy.style(style(api.palette(), colored));

            const fitView = () => {
                cy.resize();
                cy.fit(undefined, 32);
            };

            // readable start: fill height and anchor at first cycle
            const readableView = () => {
                const box = cy.elements().boundingBox();
                const padding = 32;
                const zoom = Math.min(1.1, (cy.height() - padding * 2) / box.h);
                cy.zoom(zoom);
                cy.pan({ x: padding - box.x1 * zoom, y: (cy.height() - box.h * zoom) / 2 - box.y1 * zoom });
            };

            // fit canvas height to graph proportions
            const fitHeight = () => {
                const box = cy.elements().boundingBox();
                const width = container.clientWidth || container.parentElement.clientWidth;
                if (!width || !box.w) return;
                const maxHeight = isFeatured ? 1000 : 720;
                container.style.height = `${Math.max(minHeight, Math.min(maxHeight, (width * box.h) / box.w + 64))}px`;
                fitView();
                if (isFeatured && cy.zoom() < 0.7) readableView();
            };
            fitHeight();

            // detail panel only while a module is selected
            const togglePanel = (isOpen) => {
                if (!body || body.classList.contains('has-selection') === isOpen) return;
                body.classList.toggle('has-selection', isOpen);
                cy.resize();
            };

            const clearFocus = () => {
                cy.elements().removeClass('faded highlight focus');
                renderDetails(panel, null, names);
                togglePanel(false);
            };

            const focusNode = (node, center) => {
                const related = node.predecessors().union(node.successors()).union(node);
                cy.elements().removeClass('highlight focus').addClass('faded');
                cy.nodes('.cycle-label').removeClass('faded');
                related.removeClass('faded').addClass('highlight');
                node.addClass('focus');
                renderDetails(panel, node, names);
                togglePanel(true);
                if (!center) return;
                // center on the module at a readable zoom
                const zoom = Math.max(cy.zoom(), 0.85);
                cy.animate({ center: { eles: node }, zoom }, { duration: 350 });
            };

            cy.on('tap', 'node', (event) => {
                if (!event.target.hasClass('cycle-label')) focusNode(event.target, false);
            });
            cy.on('tap', (event) => {
                if (event.target === cy) clearFocus();
            });

            // toolbar controls
            scope.querySelectorAll('[data-graph-action]').forEach((button) =>
                button.addEventListener('click', () => {
                    const action = button.dataset.graphAction;
                    if (action === 'zoom-in') cy.zoom({ level: cy.zoom() * 1.25, renderedPosition: { x: cy.width() / 2, y: cy.height() / 2 } });
                    if (action === 'zoom-out') cy.zoom({ level: cy.zoom() / 1.25, renderedPosition: { x: cy.width() / 2, y: cy.height() / 2 } });
                    if (action === 'fit') fitView();
                    if (action === 'clear') {
                        clearFocus();
                        fitHeight();
                    }
                }));

            const search = scope.querySelector('[data-graph-search]');
            search?.addEventListener('change', () => {
                const node = search.value ? cy.getElementById(search.value) : null;
                if (node && node.length) focusNode(node, true);
                else clearFocus();
            });

            panel?.addEventListener('click', (event) => {
                const target = event.target.closest('[data-graph-focus]');
                if (!target) return;
                const node = cy.getElementById(target.dataset.graphFocus);
                if (node.length) {
                    focusNode(node, true);
                    if (search) search.value = node.id();
                }
            });

            document.addEventListener('sirar:theme-changed', () => cy.style(style(api.palette(), colored)));
            window.addEventListener('resize', () => cy.resize());
            document.querySelectorAll(`[data-graph-target="${container.id}"]`).forEach((tab) =>
                tab.addEventListener('shown.bs.tab', fitHeight));
        } catch (error) {
            container.innerHTML = `<div class="cs-empty"><i class="bi bi-diagram-3"></i><div class="cs-empty-title">No se pudo cargar el grafo</div>${api.escapeHtml(error.message)}</div>`;
        }
    });
})();
