// Pharmacy Management MVC front-end scripts.

document.addEventListener('DOMContentLoaded', () => {
    const alerts = document.querySelectorAll('.alert-dismissible');
    alerts.forEach(alert => {
        setTimeout(() => {
            const closeButton = alert.querySelector('.btn-close');
            closeButton?.click();
        }, 8000);
    });

    document.querySelectorAll('form[data-confirm]').forEach(form => {
        form.addEventListener('submit', event => {
            const message = form.getAttribute('data-confirm');
            if (message && !window.confirm(message)) {
                event.preventDefault();
            }
        });
    });

    document.querySelectorAll('form[data-loading]').forEach(form => {
        form.addEventListener('submit', () => {
            const overlay = document.getElementById('globalLoadingOverlay');
            overlay?.classList.add('show');

            const submitter = form.querySelector('[type="submit"]');
            if (submitter) {
                submitter.classList.add('is-loading');
                submitter.setAttribute('disabled', 'disabled');
            }
        });
    });
});
