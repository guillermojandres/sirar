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

    // fields by role
    const syncRole = () => {
        const isStudent = form.querySelector('input[name=rol]:checked')?.value === studentRole;
        formModalEl.querySelector('[data-user-carnet]').hidden = !isStudent;
        formModalEl.querySelector('[data-user-username]').hidden = isStudent;
        formModalEl.querySelector('[data-user-password]').hidden = isStudent || editing !== null;
        formModalEl.querySelector('[data-user-temporary]').hidden = !isStudent || editing !== null;
    };
    form.querySelectorAll('input[name=rol]').forEach((radio) => radio.addEventListener('change', syncRole));

    const openForm = (user) => {
        editing = user;
        form.reset();
        showError(formModalEl.querySelector('[data-user-form-error]'), '');
        formModalEl.querySelector('[data-user-form-title]').textContent = user ? 'Editar usuario' : 'Nuevo usuario';
        formModalEl.querySelector('[data-user-form-subtitle]').textContent = user ? user.displayName : 'Cuenta de acceso';
        form.usuario.value = user?.username ?? '';
        form.carnet.value = user?.carnet ?? '';
        const role = form.querySelector(`input[name=rol][value="${user?.role ?? 'COORDINADOR'}"]`);
        if (role) role.checked = true;
        syncRole();
        window.sirarPassword.refresh(form);
        formModal.show();
    };

    const openReset = (user) => {
        target = user;
        passwordForm.reset();
        showError(passwordModalEl.querySelector('[data-password-error]'), '');
        const isStudent = Boolean(user.carnet);
        passwordModalEl.querySelector('[data-reset-input]').hidden = isStudent;
        passwordModalEl.querySelector('[data-reset-student]').hidden = !isStudent;
        passwordModalEl.querySelector('[data-reset-carnet]').textContent = user.carnet ?? '';
        passwordModalEl.querySelector('[data-password-subtitle]').textContent = `${user.username} · ${user.displayName}`;
        window.sirarPassword.refresh(passwordForm);
        passwordModal.show();
    };

    const userFromRow = (button) => JSON.parse(button.closest('tr').dataset.user);

    document.querySelector('[data-user-create]')?.addEventListener('click', () => openForm(null));

    document.addEventListener('click', (event) => {
        const edit = event.target.closest('[data-user-edit]');
        const password = event.target.closest('[data-user-password]');
        const remove = event.target.closest('[data-user-delete]');
        if (edit) openForm(userFromRow(edit));
        if (password) openReset(userFromRow(password));
        if (remove) {
            target = userFromRow(remove);
            showError(deleteModalEl.querySelector('[data-delete-error]'), '');
            deleteModalEl.querySelector('[data-delete-subtitle]').textContent = `${target.username} · ${target.displayName}`;
            deleteModal.show();
        }
    });

    formModalEl.addEventListener('shown.bs.modal', () => {
        const first = formModalEl.querySelector('[data-user-username]').hidden ? form.carnet : form.usuario;
        first.focus();
    });

    form.addEventListener('submit', async (event) => {
        event.preventDefault();
        const submit = form.querySelector('[data-user-form-submit]');
        const role = form.querySelector('input[name=rol]:checked')?.value ?? '';
        const isStudent = role === studentRole;
        const payload = {
            usuario: isStudent ? form.carnet.value.trim() : form.usuario.value.trim(),
            rol: role,
            carnet: isStudent ? form.carnet.value.trim() : null,
            contrasena: isStudent || editing ? null : form.contrasena.value || null
        };

        busy(submit, true);
        try {
            const saved = editing
                ? await api.put(`/api/usuarios/${editing.id}`, payload)
                : await api.post('/api/usuarios', payload);
            window.sirarFlash.set(editing ? `Usuario ${saved.username} actualizado.` : `Usuario ${saved.username} creado con contraseña temporal.`);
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
            await api.put(`/api/usuarios/${target.id}/contrasena`, { contrasena: target.carnet ? null : passwordForm.contrasena.value });
            window.sirarFlash.set(`Contraseña temporal asignada a ${target.username}.`);
            window.location.reload();
        } catch (exception) {
            showError(passwordModalEl.querySelector('[data-password-error]'), exception.message);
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
