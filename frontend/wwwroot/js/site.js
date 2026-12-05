// ---- Light / dark toggle (saved in localStorage; the <head> script applies it before paint) ----
document.querySelectorAll('.js-theme-toggle').forEach(function (btn) {
    btn.addEventListener('click', function () {
        var root = document.documentElement;
        var next = root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
        root.setAttribute('data-bs-theme', next);
        try { localStorage.setItem('theme', next); } catch (e) { }
    });
});

// ---- Mobile sidebar ----
(function () {
    var sidebar = document.getElementById('sidebar');
    var backdrop = document.getElementById('sidebarBackdrop');
    var toggle = document.getElementById('sidebarToggle');
    if (!sidebar || !toggle) return;
    function set(open) { sidebar.classList.toggle('open', open); backdrop.classList.toggle('show', open); }
    toggle.addEventListener('click', function () { set(!sidebar.classList.contains('open')); });
    backdrop.addEventListener('click', function () { set(false); });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape') set(false); });
})();

// ---- Confirm dialog: <form data-confirm="Message" data-confirm-title="Title" data-confirm-ok="Button label"> ----
(function () {
    var modalEl = document.getElementById('confirmModal');
    if (!modalEl || !window.bootstrap) return;
    var modal = new bootstrap.Modal(modalEl);
    var pending = null;

    document.addEventListener('submit', function (e) {
        var form = e.target;
        var msg = form.getAttribute && form.getAttribute('data-confirm');
        if (!msg) return;
        e.preventDefault();
        pending = form;
        document.getElementById('confirmTitle').textContent = form.getAttribute('data-confirm-title') || 'Are you sure?';
        document.getElementById('confirmText').textContent = msg;
        document.getElementById('confirmOk').textContent = form.getAttribute('data-confirm-ok') || 'Confirm';
        modal.show();
    });

    document.getElementById('confirmOk').addEventListener('click', function () {
        if (!pending) return;
        var form = pending; pending = null;
        modal.hide();
        form.submit(); // programmatic submit does not re-fire the submit event, so no loop
    });
})();

// ---- Live table search: <input data-table-search="#tableId"> ----
document.querySelectorAll('[data-table-search]').forEach(function (input) {
    var table = document.querySelector(input.getAttribute('data-table-search'));
    if (!table) return;
    input.addEventListener('input', function () {
        var q = input.value.trim().toLowerCase();
        table.querySelectorAll('tbody tr[data-search]').forEach(function (row) {
            row.style.display = row.getAttribute('data-search').indexOf(q) === -1 ? 'none' : '';
        });
    });
});

// ---- Status chips: <button data-status-filter="DENIED"> filters rows with data-status ----
(function () {
    var chips = document.querySelectorAll('[data-status-filter]');
    if (!chips.length) return;
    chips.forEach(function (chip) {
        chip.addEventListener('click', function () {
            var want = chip.getAttribute('data-status-filter');
            chips.forEach(function (c) { c.classList.toggle('active', c === chip); });
            document.querySelectorAll('tr[data-status]').forEach(function (row) {
                row.style.display = (want === 'ALL' || row.getAttribute('data-status') === want) ? '' : 'none';
            });
        });
    });
})();
