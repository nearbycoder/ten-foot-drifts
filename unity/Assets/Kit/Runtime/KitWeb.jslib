// Browser side of saves and page life. Works with any template.
mergeInto(LibraryManager.library, {
  $kit: { busy: false, again: false, sync: function () { if (kit.busy) { kit.again = true; return; } kit.busy = true; try { FS.syncfs(false, function () { kit.busy = false; if (kit.again) { kit.again = false; kit.sync(); } }); } catch (e) { kit.busy = false; } } },
  KitFlush__deps: ['$kit', '$FS'],
  KitFlush: function () { kit.sync(); },
  KitStorePut: function (k, v) { try { var s = UTF8ToString(v); if (s) localStorage.setItem(UTF8ToString(k), s); else localStorage.removeItem(UTF8ToString(k)); } catch (e) {} },
  KitStoreGet: function (k) { var s = ''; try { s = localStorage.getItem(UTF8ToString(k)) || ''; } catch (e) {} var n = lengthBytesUTF8(s) + 1, p = _malloc(n); stringToUTF8(s, p, n); return p; },
  KitCopy: function (t) { var s = UTF8ToString(t); function old() { var a = document.createElement('textarea'); a.value = s; a.style.position = 'fixed'; a.style.opacity = 0; document.body.appendChild(a); a.select(); try { document.execCommand('copy'); } catch (e) {} a.remove(); } try { navigator.clipboard.writeText(s).catch(old); } catch (e) { old(); } },
  KitDpr: function () { try { var c = Module['canvas']; if (c && c.clientWidth) return c.width / c.clientWidth; } catch (e) {} return window.devicePixelRatio || 1; },
  KitBuzz: function (ms) { try { if (navigator.vibrate) navigator.vibrate(ms); } catch (e) {} },
  KitCalm: function () { try { return matchMedia('(prefers-reduced-motion: reduce)').matches ? 1 : 0; } catch (e) { return 0; } },
  KitWatch: function (o) {
    var name = UTF8ToString(o); function say(m) { try { SendMessage(name, m); } catch (e) {} }
    document.addEventListener('visibilitychange', function () { say(document.hidden ? 'OnPageHide' : 'OnPageShow'); wake(); }); window.addEventListener('pagehide', function () { say('OnPageHide'); }); window.addEventListener('pageshow', function () { say('OnPageShow'); });
    // Browsers keep sound off until the first touch, and iOS turns it off again after a call or a lock.
    function wake() { try { var c = (typeof WEBAudio !== 'undefined' && WEBAudio.audioContext) || null; if (c && c.state !== 'running' && !document.hidden) c.resume(); } catch (e) {} }
    ['pointerdown', 'pointerup', 'touchend', 'keydown'].forEach(function (e) { window.addEventListener(e, wake, { capture: true, passive: true }); });
  }
});
