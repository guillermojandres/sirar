(() => {
    const storageKey = 'sirar-theme-preference';
    const modes = ['system', 'light', 'dark'];
    const labels = { system: 'Sistema', light: 'Claro', dark: 'Oscuro' };
    const icons = { system: 'bi-circle-half', light: 'bi-sun', dark: 'bi-moon-stars' };
    const media = window.matchMedia('(prefers-color-scheme: dark)');

    const readPreference = () => {
        try {
            const value = localStorage.getItem(storageKey);
            return modes.includes(value) ? value : 'system';
        } catch {
            return 'system';
        }
    };

    let preference = readPreference();

    const resolve = (mode) => (mode === 'system' ? (media.matches ? 'dark' : 'light') : mode);

    const apply = () => {
        document.documentElement.setAttribute('data-bs-theme', resolve(preference));
        document.dispatchEvent(new CustomEvent('sirar:theme-changed'));
        document.querySelectorAll('[data-theme-toggle]').forEach((button) => {
            const next = modes[(modes.indexOf(preference) + 1) % modes.length];
            button.querySelector('i').className = `bi ${icons[preference]}`;
            const text = button.querySelector('[data-theme-label]');
            if (text) text.textContent = labels[preference];
            button.setAttribute('aria-label', `Tema: ${labels[preference]}. Cambiar a ${labels[next]}`);
            button.setAttribute('title', `Tema: ${labels[preference]} (siguiente: ${labels[next]})`);
        });
    };

    media.addEventListener('change', () => {
        if (preference === 'system') apply();
    });

    document.addEventListener('click', (event) => {
        const button = event.target.closest('[data-theme-toggle]');
        if (!button) return;
        preference = modes[(modes.indexOf(preference) + 1) % modes.length];
        try {
            localStorage.setItem(storageKey, preference);
        } catch {
            // session only
        }
        apply();
    });

    document.addEventListener('DOMContentLoaded', apply);
})();
