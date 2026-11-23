window.sirarApi = (() => {
    const csrfToken = () => document.querySelector('meta[name="csrf-token"]')?.content ?? '';

    const request = async (method, url, body) => {
        const options = {
            method,
            credentials: 'same-origin',
            headers: { Accept: 'application/json', 'X-CSRF-TOKEN': csrfToken() }
        };

        if (body !== undefined) {
            options.headers['Content-Type'] = 'application/json';
            options.body = JSON.stringify(body);
        }

        const response = await fetch(url, options);
        const isJson = response.headers.get('content-type')?.includes('json');
        const data = isJson ? await response.json() : null;
        if (!response.ok && !(data && 'isValid' in data)) {
            const message = data?.detail ?? data?.title ?? `Error ${response.status}`;
            throw new Error(message);
        }

        return data;
    };

    // theme-aware colors for charts and graphs
    const palette = () => {
        const styles = getComputedStyle(document.documentElement);
        const read = (name) => styles.getPropertyValue(name).trim();
        return {
            primary: read('--cs-primary'),
            onPrimary: read('--cs-on-primary'),
            brandInk: read('--cs-brand-ink'),
            accent: read('--cs-accent'),
            accentInk: read('--cs-accent-ink'),
            text: read('--cs-text'),
            muted: read('--cs-muted'),
            border: read('--cs-border'),
            outline: read('--cs-outline'),
            card: read('--cs-card'),
            surface: read('--cs-surface'),
            surfaceRaised: read('--cs-surface-raised'),
            success: read('--cs-success'),
            info: read('--cs-info')
        };
    };

    const escapeHtml = (value) =>
        String(value ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

    // multipart upload with the csrf header
    const upload = async (url, formData) => {
        const response = await fetch(url, {
            method: 'POST',
            credentials: 'same-origin',
            headers: { Accept: 'application/json', 'X-CSRF-TOKEN': csrfToken() },
            body: formData
        });
        const data = response.headers.get('content-type')?.includes('json') ? await response.json() : null;
        if (!response.ok) throw new Error(data?.detail ?? data?.title ?? `Error ${response.status}`);
        return data;
    };

    return {
        upload,
        get: (url) => request('GET', url),
        post: (url, body) => request('POST', url, body ?? {}),
        put: (url, body) => request('PUT', url, body ?? {}),
        del: (url) => request('DELETE', url),
        palette,
        escapeHtml
    };
})();
