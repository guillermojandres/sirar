(() => {
    const form = document.querySelector('[data-ingestion-form]');
    if (!form) return;

    const input = form.querySelector('input[type=file]');
    const drop = form.querySelector('[data-ingestion-drop]');
    const name = form.querySelector('[data-ingestion-name]');
    const meta = form.querySelector('[data-ingestion-meta]');
    const submit = form.querySelector('[data-ingestion-submit]');
    const defaultName = name.textContent;
    const defaultMeta = meta.innerHTML;

    const formatSize = (bytes) => (bytes < 1024 * 1024 ? `${(bytes / 1024).toFixed(1)} KB` : `${(bytes / 1024 / 1024).toFixed(2)} MB`);

    const render = () => {
        const file = input.files[0];
        drop.classList.toggle('has-file', Boolean(file));
        submit.disabled = !file;
        if (!file) {
            name.textContent = defaultName;
            meta.innerHTML = defaultMeta;
            return;
        }

        name.textContent = file.name;
        meta.innerHTML = `<span class="cs-chip state-available"><i class="bi bi-file-earmark-check" aria-hidden="true"></i>${formatSize(file.size)}</span>`;
    };

    input.addEventListener('change', render);

    ['dragenter', 'dragover'].forEach((type) =>
        drop.addEventListener(type, (event) => {
            event.preventDefault();
            drop.classList.add('is-dragging');
        }));

    ['dragleave', 'drop'].forEach((type) =>
        drop.addEventListener(type, (event) => {
            event.preventDefault();
            drop.classList.remove('is-dragging');
        }));

    drop.addEventListener('drop', (event) => {
        if (!event.dataTransfer.files.length) return;
        input.files = event.dataTransfer.files;
        render();
    });

    form.addEventListener('submit', () => {
        submit.disabled = true;
        submit.innerHTML = '<span class="spinner-border spinner-border-sm" aria-hidden="true"></span><span>Procesando</span>';
    });
})();
