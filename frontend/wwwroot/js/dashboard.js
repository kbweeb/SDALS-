(function () {
    var state = document.getElementById('lockState');
    if (!state) return;

    function $(id) { return document.getElementById(id); }

    function render(s) {
        s = s || {};
        var raw = (s.lockState || '').toUpperCase();
        var kind = raw.indexOf('UNLOCK') === 0 ? 'unlocked' : raw.indexOf('LOCK') === 0 ? 'locked' : 'unknown';
        state.setAttribute('data-state', kind);
        $('lockLabel').textContent = kind === 'locked' ? 'Locked' : kind === 'unlocked' ? 'Unlocked' : 'Waiting for device';

        $('lastSeen').textContent = s.lastSeen ? 'Last seen ' + new Date(s.lastSeen).toLocaleString() : 'No telemetry received yet';

        var bat = s.battery;
        $('batteryText').textContent = bat == null ? '–' : bat + '%';
        var bar = $('batteryBar');
        bar.style.width = (bat == null ? 0 : Math.max(0, Math.min(bat, 100))) + '%';
        bar.setAttribute('data-level', bat != null && bat < 20 ? 'low' : bat != null && bat >= 50 ? 'ok' : 'mid');
        bar.parentElement.setAttribute('aria-valuenow', bat == null ? '' : bat);

        var lq = s.linkQuality;
        $('linkText').textContent = lq == null ? '–' : lq;
        $('linkBar').style.width = (lq == null ? 0 : Math.max(0, Math.min(lq / 255 * 100, 100))) + '%';
        $('linkBar').parentElement.setAttribute('aria-valuenow', lq == null ? '' : lq);
    }

    function poll() {
        fetch(window.__statusUrl, { headers: { 'Accept': 'application/json' }, credentials: 'same-origin' })
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (s) { if (s) render(s); })
            .catch(function () { /* backend blip: keep showing the last values */ });
    }

    render(window.__initialStatus);
    setInterval(poll, 10000);
})();
