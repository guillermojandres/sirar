// reusable csv import modal: every [data-import-modal] is configured by its data attributes
(() => {
    const api = window.sirarApi;
    const escape = api.escapeHtml;
    const number = (value) => Number(value ?? 0).toLocaleString('es-SV');
    const formatSize = (bytes) => (bytes < 1024 * 1024 ? `${(bytes / 1024).toFixed(1)} KB` : `${(bytes / 1024 / 1024).toFixed(2)} MB`);
    const formatDate = (value) => new Date(value).toLocaleString('es-SV', { dateStyle: 'short', timeStyle: 'short' });

    const stat = (label, value, tone, icon) => `
        <div class="col-6 col-md-3">
            <div class="import-stat">
                <span class="cs-stat-icon tone-${tone}" aria-hidden="true"><i class="bi ${icon}"></i></span>
                <div><div class="cs-stat-label">${label}</div><div class="import-stat-value">${value}</div></div>
            </div>
        </div>`;

    const init = (modal) => {
        const form = modal.querySelector('[data-import-form]');
        const input = form.querySelector('input[type=file]');
        const drop = modal.querySelector('[data-import-drop]');
        const name = modal.querySelector('[data-import-name]');
        const meta = modal.querySelector('[data-import-meta]');
        const error = modal.querySelector('[data-import-error]');
        const result = modal.querySelector('[data-import-result]');
        const submit = modal.querySelector('[data-import-submit]');
        const reset = modal.querySelector('[data-import-reset]');
        const report = modal.querySelector('[data-import-report]');
        const historyBody = modal.querySelector('[data-import-history]');
        const defaults = { name: name.textContent, meta: meta.innerHTML, submit: submit.innerHTML };

        const showError = (message) => {
            error.className = 'cs-alert cs-alert-error';
            error.innerHTML = `<i class="bi bi-x-octagon-fill" aria-hidden="true"></i><div>${escape(message)}</div>`;
            error.hidden = !message;
        };

        const renderFile = () => {
            const file = input.files[0];
            drop.classList.toggle('has-file', Boolean(file));
            submit.disabled = !file;
            name.textContent = file ? file.name : defaults.name;
            meta.innerHTML = file
                ? `<span class="cs-chip state-available"><i class="bi bi-file-earmark-check" aria-hidden="true"></i>${formatSize(file.size)}</span>`
                : defaults.meta;
        };

        const toggleState = (showResult) => {
            form.hidden = showResult;
            result.hidden = !showResult;
            submit.hidden = showResult;
            reset.hidden = !showResult;
            report.hidden = !showResult;
        };

        const clear = () => {
            form.reset();
            renderFile();
            showError('');
            toggleState(false);
            submit.innerHTML = defaults.submit;
        };

        const renderResult = (summary) => {
            const clean = summary.rejectedRows === 0;
            modal.querySelector('[data-import-banner]').innerHTML = `
                <div class="cs-alert ${clean ? 'cs-alert-success' : 'cs-alert-info'} mb-3">
                    <i class="bi ${clean ? 'bi-patch-check-fill' : 'bi-info-circle-fill'}" aria-hidden="true"></i>
                    <div><strong>${escape(summary.fileName)}</strong> · ${number(summary.loadedRows)} registros cargados · ${number(summary.milliseconds)} ms</div>
                </div>`;
            modal.querySelector('[data-import-stats]').innerHTML =
                stat('Registros', number(summary.totalRows), 'neutral', 'bi-filetype-csv') +
                stat('Cargados', number(summary.loadedRows), 'success', 'bi-check2-circle') +
                stat('Rechazados', number(summary.rejectedRows), clean ? 'success' : 'error', 'bi-x-octagon') +
                stat('Hechos en el DW', number(summary.totalFacts), 'primary', 'bi-database');

            const rejections = summary.rejections ?? [];
            modal.querySelector('[data-import-rejections-title]').hidden = rejections.length === 0;
            modal.querySelector('.import-rejections').hidden = rejections.length === 0;
            modal.querySelector('[data-import-rejections]').innerHTML = rejections.map((r) => `
                <tr>
                    <td class="text-end tabular text-muted">${r.line}</td>
                    <td class="fw-semibold">${escape(r.reason)}</td>
                    <td class="font-mono small text-muted">${escape(r.content)}</td>
                </tr>`).join('');

            report.href = modal.dataset.reportUrl.replace('{id}', summary.id);
            toggleState(true);
        };

        const loadHistory = async () => {
            try {
                const items = await api.get(modal.dataset.historyUrl);
                historyBody.innerHTML = items.length === 0
                    ? '<tr><td colspan="5" class="text-muted">Sin cargas registradas</td></tr>'
                    : items.map((item) => `
                        <tr>
                            <td class="small text-nowrap">${formatDate(item.createdAt)}</td>
                            <td><div class="fw-semibold text-truncate import-file-name">${escape(item.fileName)}</div><div class="small text-muted">${escape(item.username ?? '')}</div></td>
                            <td class="text-end tabular text-success">${number(item.loadedRows)}</td>
                            <td class="text-end tabular ${item.rejectedRows > 0 ? 'text-danger' : ''}">${number(item.rejectedRows)}</td>
                            <td class="text-end"><a class="btn btn-ghost btn-sm" href="${modal.dataset.reportUrl.replace('{id}', item.id)}" download title="PDF" aria-label="PDF de ${escape(item.fileName)}"><i class="bi bi-file-earmark-pdf" aria-hidden="true"></i></a></td>
                        </tr>`).join('');
            } catch (exception) {
                historyBody.innerHTML = `<tr><td colspan="5" class="text-danger">${escape(exception.message)}</td></tr>`;
            }
        };

        input.addEventListener('change', renderFile);
        ['dragenter', 'dragover'].forEach((type) => drop.addEventListener(type, (event) => {
            event.preventDefault();
            drop.classList.add('is-dragging');
        }));
        ['dragleave', 'drop'].forEach((type) => drop.addEventListener(type, (event) => {
            event.preventDefault();
            drop.classList.remove('is-dragging');
        }));
        drop.addEventListener('drop', (event) => {
            if (!event.dataTransfer.files.length) return;
            input.files = event.dataTransfer.files;
            renderFile();
        });

        submit.addEventListener('click', async () => {
            if (!input.files.length) return;
            showError('');
            submit.disabled = true;
            submit.innerHTML = '<span class="spinner-border spinner-border-sm" aria-hidden="true"></span><span>Procesando</span>';
            try {
                const summary = await api.upload(modal.dataset.uploadUrl, new FormData(form));
                renderResult(summary);
                document.dispatchEvent(new CustomEvent('sirar:import-completed', { detail: { modal: modal.id, summary } }));
            } catch (exception) {
                showError(exception.message);
                submit.disabled = false;
                submit.innerHTML = defaults.submit;
            }
        });

        reset.addEventListener('click', clear);
        modal.querySelector('[data-import-history-tab]').addEventListener('shown.bs.tab', loadHistory);
        modal.addEventListener('hidden.bs.modal', clear);
    };

    document.querySelectorAll('[data-import-modal]').forEach(init);
})();
