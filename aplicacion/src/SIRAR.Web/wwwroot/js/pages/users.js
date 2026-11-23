(() => {
    const api = window.sirarApi;
    const formModalEl = document.getElementById('user-form-modal');
    if (!formModalEl) return;

    const formModal = bootstrap.Modal.getOrCreateInstance(formModalEl);
    const passwordModalEl = document.getElementById('user-password-modal');
    const passwordModal = bootstrap.Modal.getOrCreateInstance(passwordModalEl);
    const deleteModalEl = document.getElementById('user-delete-modal');
    const deleteModal = bootstrap.Modal.getOrCreateInstance(deleteModalEl);

    const form = formModalEl.querySelector('[data-user-form]');
    const passwordForm = passwordModalEl.querySelector('[data-password-form]');
    const studentRole = 'ESTUDIANTE';
    let editing = null;
    let target = null;

    const showError = (host, message) => {
        host.className = 'cs-alert cs-alert-error';
        host.innerHTML = `<i class="bi bi-x-octagon-fill" aria-hidden="true"></i><div>${api.escapeHtml(message)}</div>`;
        host.hidden = !message;
    };

    const busy = (button, isBusy) => {
        button.disabled = isBusy;
        button.classList.toggle('is-busy', isBusy);
    };

    // live password policy feedback
    const bindRules = (scope) => {
        const input = scope.querySelector('input[type=password], input[name=contrasena]');
        const rules = scope.querySelector('[data-password-rules]');
        const checks = { length: (v) => v.length >= 8, letter: (v) => /\p{L}/u.test(v), digit: (v) => /\d/.test(v) };
        const render = () => {
            Object.entries(checks).forEach(([key, check]) => {
                const chip = rules.querySelector(`[data-rule="${key}"]`);
                const ok = check(input.value);
                chip.classList.toggle('is-met', ok);
                chip.querySelector('i').className = `bi ${ok ? 'bi-check-circle-fill' : 'bi-circle'}`;
            });
        };
        input.addEventListener('input', render);
        return render;
    };

    const renderFormRules = bindRules(form);
    const renderResetRules = bindRules(passwordForm);

    document.querySelectorAll('[data-password-toggle]').forEach((button) =>
        button.addEventListener('click', () => {
            const input = button.parentElement.querySelector('input');
            const visible = input.type === 'text';
            input.type = visible ? 'password' : 'text';
            button.querySelector('i').className = `bi ${visible ? 'bi-eye' : 'bi-eye-slash'}`;
            button.setAttribute('aria-label', visible ? 'Mostrar contraseña' : 'Ocultar contraseña');
        }));

    const syncCarnet = () => {
        const role = form.querySelector('input[name=rol]:checked')?.value;
        formModalEl.querySelector('[data-user-carnet]').hidden = role !== studentRole;
    };
    form.querySelectorAll('input[name=rol]').forEach((radio) => radio.addEventListener('change', syncCarnet));

    const openForm = (user) => {
        editing = user;
        form.reset();
        showError(formModalEl.querySelector('[data-user-form-error]'), '');
        formModalEl.querySelector('[data-user-form-title]').textContent = user ? 'Editar usuario' : 'Nuevo usuario';
        formModalEl.querySelector('[data-user-form-subtitle]').textContent = user ? user.displayName : 'Cuenta de acceso';
        formModalEl.querySelector('[data-user-password-label]').textContent = user ? 'Nueva contraseña' : 'Contraseña';
        form.usuario.value = user?.username ?? '';
        form.carnet.value = user?.carnet ?? '';
        const role = form.querySelector(`input[name=rol][value="${user?.role ?? 'COORDINADOR'}"]`);
        if (role) role.checked = true;
        syncCarnet();
        renderFormRules();
        formModal.show();
    };

    const userFromRow = (button) => JSON.parse(button.closest('tr').dataset.user);

    document.querySelector('[data-user-create]')?.addEventListener('click', () => openForm(null));

    document.addEventListener('click', (event) => {
        const edit = event.target.closest('[data-user-edit]');
        const password = event.target.closest('[data-user-password]');
        const remove = event.target.closest('[data-user-delete]');
        if (edit) openForm(userFromRow(edit));
        if (password) {
            target = userFromRow(password);
            passwordForm.reset();
            renderResetRules();
            showError(passwordModalEl.querySelector('[data-password-error]'), '');
            passwordModalEl.querySelector('[data-password-subtitle]').textContent = `${target.username} · ${target.displayName}`;
            passwordModal.show();
        }
        if (remove) {
            target = userFromRow(remove);
            showError(deleteModalEl.querySelector('[data-delete-error]'), '');
            deleteModalEl.querySelector('[data-delete-subtitle]').textContent = `${target.username} · ${target.displayName}`;
            deleteModal.show();
        }
    });

    formModalEl.addEventListener('shown.bs.modal', () => form.usuario.focus());

    form.addEventListener('submit', async (event) => {
        event.preventDefault();
        const submit = form.querySelector('[data-user-form-submit]');
        const role = form.querySelector('input[name=rol]:checked')?.value ?? '';
        const payload = {
            usuario: form.usuario.value.trim(),
            rol: role,
            carnet: role === studentRole ? form.carnet.value.trim() : null,
            contrasena: form.contrasena.value || null
        };

        busy(submit, true);
        try {
            if (editing) await api.put(`/api/usuarios/${editing.id}`, payload);
            else await api.post('/api/usuarios', payload);
            window.sirarFlash.set(editing ? `Usuario ${payload.usuario} actualizado.` : `Usuario ${payload.usuario} creado.`);
            window.location.reload();
        } catch (exception) {
            showError(formModalEl.querySelector('[data-user-form-error]'), exception.message);
            busy(submit, false);
        }
    });

    passwordForm.addEventListener('submit', async (event) => {
        event.preventDefault();
        const submit = passwordForm.querySelector('[type=submit]');
        busy(submit, true);
        try {
            await api.put(`/api/usuarios/${target.id}/contrasena`, { contrasena: passwordForm.contrasena.value });
            passwordModal.hide();
            window.sirarFlash.show(`Contraseña de ${target.username} actualizada.`);
        } catch (exception) {
            showError(passwordModalEl.querySelector('[data-password-error]'), exception.message);
        } finally {
            busy(submit, false);
        }
    });

    deleteModalEl.querySelector('[data-delete-confirm]').addEventListener('click', async (event) => {
        const button = event.currentTarget;
        busy(button, true);
        try {
            await api.del(`/api/usuarios/${target.id}`);
            window.sirarFlash.set(`Usuario ${target.username} eliminado.`);
            window.location.reload();
        } catch (exception) {
            showError(deleteModalEl.querySelector('[data-delete-error]'), exception.message);
            busy(button, false);
        }
    });
})();
