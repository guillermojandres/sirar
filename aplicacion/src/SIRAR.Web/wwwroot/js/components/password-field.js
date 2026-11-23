// password toggle and rules
(() => {
    const checks = {
        length: (v) => v.length >= 8,
        letter: (v) => /\p{L}/u.test(v),
        digit: (v) => /\d/.test(v),
        symbol: (v) => /[^\p{L}\d\s]/u.test(v)
    };

    const render = (field) => {
        const input = field.querySelector('input');
        field.querySelectorAll('[data-rule]').forEach((chip) => {
            const ok = checks[chip.dataset.rule](input.value);
            chip.classList.toggle('is-met', ok);
            chip.querySelector('i').className = `bi ${ok ? 'bi-check-circle-fill' : 'bi-circle'}`;
        });
    };

    const bind = (field) => {
        const input = field.querySelector('input');
        const toggle = field.querySelector('[data-password-toggle]');
        input.addEventListener('input', () => render(field));
        toggle?.addEventListener('click', () => {
            const visible = input.type === 'text';
            input.type = visible ? 'password' : 'text';
            toggle.querySelector('i').className = `bi ${visible ? 'bi-eye' : 'bi-eye-slash'}`;
            toggle.setAttribute('aria-label', visible ? 'Mostrar contraseña' : 'Ocultar contraseña');
        });
        render(field);
    };

    document.querySelectorAll('[data-password-field]').forEach(bind);
    window.sirarPassword = { refresh: (scope) => scope.querySelectorAll('[data-password-field]').forEach(render) };
})();
