(() => {
    const root = document.querySelector('[data-simulator]');
    if (!root) return;

    const api = window.sirarApi;
    const stackEl = root.querySelector('[data-sim-stack]');
    const creditsEl = root.querySelector('[data-sim-credits]');
    const countEl = root.querySelector('[data-sim-count]');
    const feedbackEl = root.querySelector('[data-sim-feedback]');
    const undoButton = root.querySelector('[data-sim-undo]');
    const clearButton = root.querySelector('[data-sim-clear]');
    const emptyEl = root.querySelector('[data-sim-empty]');

    const showFeedback = (message, isError) => {
        feedbackEl.className = `cs-alert ${isError ? 'cs-alert-error' : 'cs-alert-success'}`;
        feedbackEl.innerHTML = `<i class="bi ${isError ? 'bi-x-octagon-fill' : 'bi-check-circle-fill'}" aria-hidden="true"></i><div>${api.escapeHtml(message)}</div>`;
        feedbackEl.hidden = false;
    };

    const render = (state) => {
        const steps = state.steps ?? [];
        stackEl.innerHTML = steps
            .map((step, index) => `
                <div class="sim-step">
                    <span class="sim-step-index">${index + 1}</span>
                    <div class="flex-grow-1">
                        <div class="module-code">${api.escapeHtml(step.code)}</div>
                        <div class="fw-semibold">${api.escapeHtml(step.name)}</div>
                    </div>
                    <span class="text-muted small tabular">${step.credits} UV</span>
                </div>`)
            .join('');
        emptyEl.hidden = steps.length > 0;
        creditsEl.textContent = state.totalCredits ?? 0;
        countEl.textContent = steps.length;
        undoButton.disabled = steps.length === 0;
        clearButton.disabled = steps.length === 0;

        const selected = new Set(steps.map((s) => s.code));
        root.querySelectorAll('[data-sim-add]').forEach((button) => {
            const isSelected = selected.has(button.dataset.simAdd);
            button.disabled = isSelected;
            button.closest('.sim-option').classList.toggle('is-selected', isSelected);
        });
    };

    const run = async (action, button) => {
        if (button) button.disabled = true;
        try {
            const state = await action();
            render(state);
            showFeedback(state.message, !state.isValid);
        } catch (error) {
            showFeedback(error.message, true);
        } finally {
            if (button && !button.closest('.sim-option')?.classList.contains('is-selected')) button.disabled = false;
        }
    };

    root.addEventListener('click', (event) => {
        const add = event.target.closest('[data-sim-add]');
        if (add) run(() => api.post('/api/simulador/agregar', { codigo: add.dataset.simAdd }), add);
    });

    root.querySelectorAll('[data-sim-try]').forEach((form) =>
        form.addEventListener('submit', (event) => {
            event.preventDefault();
            const code = form.querySelector('select').value;
            if (code) run(() => api.post('/api/simulador/agregar', { codigo: code }));
        }));

    undoButton.addEventListener('click', () => run(() => api.post('/api/simulador/deshacer'), undoButton));
    clearButton.addEventListener('click', () => run(() => api.del('/api/simulador'), clearButton));

    api.get('/api/simulador').then(render).catch((error) => showFeedback(error.message, true));
})();
