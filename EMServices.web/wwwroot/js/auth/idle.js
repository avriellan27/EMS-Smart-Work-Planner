// Idle sign out: warning at 4 minutes, sign out at 5 minutes.
// The server cookie also expires after 5 minutes, so this still works if the tab is closed.
(function () {
  const WARN_AFTER = 4 * 60 * 1000;
  const SIGN_OUT_AFTER = 5 * 60 * 1000;
  let lastActive = Date.now();
  let modal = null;
  let signingOut = false; // submit only once

  const reset = () => { if (!modal) lastActive = Date.now(); };
  ['mousemove', 'keydown', 'click', 'scroll', 'touchstart'].forEach(ev =>
    document.addEventListener(ev, reset, { passive: true }));

  setInterval(() => {
    const idle = Date.now() - lastActive;
    if (idle >= SIGN_OUT_AFTER) {
      if (!signingOut) { signingOut = true; document.getElementById('idleSignOutForm').submit(); }
      return;
    }
    if (idle >= WARN_AFTER && !modal) modal = showWarning();
  }, 1000);

  function showWarning() {
    const bg = document.createElement('div');
    bg.className = "em-modal-bg";
    bg.innerHTML = `
      <div class="em-card em-modal" role="alertdialog" aria-labelledby="idleTitle">
        <h2 id="idleTitle">Still there?</h2>
        <p>You have been inactive for 4 minutes.</p>
        <p>You will be signed out after 5 minutes of inactivity.</p>
        <div class="em-btn-row">
          <button class="btn-em-primary" id="staySignedIn">Stay signed in</button>
          <button class="btn-em-outline" id="idleSignOut">Sign out</button>
        </div>
      </div>`;
    document.body.append(bg);
    bg.querySelector('#staySignedIn').focus();
    bg.querySelector('#staySignedIn').onclick = async () => {
      await fetch('/keep-alive'); // refreshes the sign in cookie
      bg.remove(); modal = null; lastActive = Date.now();
    };
    bg.querySelector('#idleSignOut').onclick = () => {
      const f = document.getElementById('idleSignOutForm');
      f.querySelector('[name=reason]').value = '';
      f.submit();
    };
    return bg;
  }
})();
