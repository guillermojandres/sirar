(() => {
    const storageKey = 'sirar-sidebar';
    const root = document.documentElement;

    const sync = () => {
        const collapsed = root.getAttribute('data-sidebar') === 'collapsed';
        document.querySelectorAll('[data-sidebar-toggle]').forEach((button) => {
            const label = collapsed ? 'Expandir menú' : 'Contraer menú';
            button.setAttribute('aria-label', label);
            button.setAttribute('title', label);
            button.setAttribute('aria-expanded', String(!collapsed));
            button.querySelector('i').className = `bi ${collapsed ? 'bi-layout-sidebar' : 'bi-layout-sidebar-inset'}`;
        });
    };

    document.addEventListener('click', (event) => {
        if (!event.target.closest('[data-sidebar-toggle]')) return;
        const collapsed = root.getAttribute('data-sidebar') !== 'collapsed';
        if (collapsed) root.setAttribute('data-sidebar', 'collapsed');
        else root.removeAttribute('data-sidebar');
        try {
            localStorage.setItem(storageKey, collapsed ? 'collapsed' : 'expanded');
        } catch {
            // session only
        }
        sync();
        window.dispatchEvent(new Event('resize'));
    });

    document.addEventListener('DOMContentLoaded', sync);
})();
