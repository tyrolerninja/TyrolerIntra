// Tirolerband Aalburg – site.js

// Booking form submission via fetch (prevents full page reload on success)
document.addEventListener('DOMContentLoaded', function () {

    // ── Booking form ──────────────────────────────────────────────
    const bookingForm = document.getElementById('booking-form');
    if (bookingForm) {
        bookingForm.addEventListener('submit', async function (e) {
            e.preventDefault();
            const btn = bookingForm.querySelector('[type=submit]');
            const successEl = document.getElementById('booking-success');
            const errorEl = document.getElementById('booking-error');
            if (successEl) successEl.classList.add('d-none');
            if (errorEl) errorEl.classList.add('d-none');
            btn.disabled = true;
            btn.textContent = 'Sender...';
            try {
                const formData = new FormData(bookingForm);
                const resp = await fetch(bookingForm.action, {
                    method: 'POST',
                    body: formData,
                    headers: { 'X-Requested-With': 'XMLHttpRequest' }
                });
                if (resp.ok) {
                    bookingForm.reset();
                    if (successEl) successEl.classList.remove('d-none');
                } else {
                    if (errorEl) errorEl.classList.remove('d-none');
                }
            } catch {
                if (errorEl) errorEl.classList.remove('d-none');
            } finally {
                btn.disabled = false;
                btn.textContent = 'Send besked';
            }
        });
    }

    // ── Navbar shrink on scroll ────────────────────────────────────
    const navbar = document.querySelector('.navbar-public');
    if (navbar) {
        window.addEventListener('scroll', function () {
            navbar.style.background = window.scrollY > 60
                ? 'rgba(27,67,50,1)'
                : 'rgba(27,67,50,0.97)';
        });
    }

    // ── Collapse remaining gigs list ──────────────────────────────
    // (Bootstrap collapse handles this via data attributes)

    // ── RSVP active state ─────────────────────────────────────────
    // Highlight the active RSVP button after page load
    document.querySelectorAll('.rsvp-button-group').forEach(function (group) {
        const current = group.dataset.current;
        if (current) {
            const btn = group.querySelector('[data-rsvp="' + current + '"]');
            if (btn) btn.classList.add('active');
        }
    });
});
