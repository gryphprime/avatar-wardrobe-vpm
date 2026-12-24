/* Shared browser helpers. No framework or external runtime dependency. */
(function (global) {
  "use strict";
  var savedFocus = new WeakMap(), session = "", avatarId = 0;
  function text(node, value) {
    if (!node) return;
    value = value == null ? "" : String(value);
    if (node.textContent !== value) node.textContent = value;
  }
  function escape(value) {
    return String(value == null ? "" : value).replace(/[&<>"']/g, function (c) {
      return {"&":"&amp;", "<":"&lt;", ">":"&gt;", '"':"&quot;", "'":"&#39;"}[c];
    });
  }
  function stored(key, fallback) {
    try { var value = localStorage.getItem(key); return value == null ? fallback : value; }
    catch (_) { return fallback; }
  }
  function store(key, value) { try { localStorage.setItem(key, value); } catch (_) {} }
  // Reuse keyed DOM nodes. Move only nodes whose order actually changes.
  function reconcile(parent, items, keyOf, create, update) {
    var old = new Map(), seen = new Map(), retained = new Set();
    Array.from(parent.children).forEach(function (node) {
      if (node._wardrobeKey != null) old.set(node._wardrobeKey, node);
    });
    var cursor = parent.firstElementChild;
    items.forEach(function (item, index) {
      var base = String(keyOf(item)), occurrence = seen.get(base) || 0;
      seen.set(base, occurrence + 1);
      var key = JSON.stringify([base, occurrence]);
      var node = old.get(key) || create(item, index);
      node._wardrobeKey = key;
      if (node !== cursor) parent.insertBefore(node, cursor);
      cursor = node.nextElementSibling;
      retained.add(node);
      update(node, item, index);
    });
    Array.from(parent.children).forEach(function (node) { if (!retained.has(node)) node.remove(); });
  }
  var queuedWrites = new Set(["item_parts", "cache_clear", "install", "remove", "preset_remove_item", "part_toggles", "item_settings", "menu_groups", "menu_execute", "scene_execute", "appearance_apply", "appearance_tool", "appearance_optimizer_apply", "regenerate_toggles", "migrate_avatar", "preset_save", "preset_delete", "preset_assign", "preset_show", "preset_include", "looks_copy", "avatar_base", "workflow", "preset_appearance_save", "preset_appearance_apply", "batch_preset_config", "batch_preset_blends", "batch_preset_items", "batch_preset_faceemo", "batch_preset_from_scene", "batch_outfit_set", "batch_import", "batch_config_set", "batch_defaults_set", "batch_blendshape", "batch_item", "batch_faceemo", "preset_copy"]);
  var language="en", translate=function(key){return key;};
  async function request(path, options) {
    options = options || {};
    var controller = new AbortController(), upstream = options.signal;
    var relay = function () { controller.abort(); };
    if (upstream) {
      if (upstream.aborted) controller.abort();
      else upstream.addEventListener("abort", relay, {once:true});
    }
    var timer = setTimeout(function () { controller.abort(); }, options.timeout || 45000);
    var init = Object.assign({}, options, {signal:controller.signal, cache:options.cache || "no-store"});
    delete init.timeout; delete init.binary;
    var url = new URL(path, location.href);
    var reads = new Set(["organization", "looks_copy_review", "state", "families", "family", "installed", "nameResult", "shops", "diag", "thumb",
      "write_result", "operation_context", "operation_result", "snapshot", "preset_appearance", "preset_appearance_export", "appearance_snapshot", "appearance_textures", "appearance_tools", "menu_snapshot", "scene_snapshot", "scene_upload_review", "upload_result", "upload_status", "batch_state", "batch_job", "batch_export", "presets", "prefab_presets", "batch_thumb_img", "batch_unassigned", "preset_copy_sources", "look_thumb", "look_thumb_original", "look_photo", "look_shot", "look_studio_clip", "look_links"]);
    var endpoint = url.pathname.split("/").pop(), op = url.searchParams.get("op");
    var read = reads.has(endpoint) || (["batch_blendshape", "batch_item", "batch_faceemo"].includes(endpoint) && (!op || op === "get"));
    if (endpoint === "menu_groups" && !op) read = true;
    if (endpoint === "item_parts" && !op) read = true;
    if (endpoint === "thumb" && url.searchParams.get("retry") === "1") read = false;
    if (url.origin === location.origin && url.pathname.startsWith("/api/")) {
      if(!url.searchParams.has("lang"))url.searchParams.set("lang",language);
      // State changes are POST-only and reject cross-origin requests in the Unity host.
      init.method = options.method || (read ? "GET" : "POST");
      read = init.method === "GET";
      if (!read) {
        init.headers = Object.assign({}, init.headers, {"X-Wardrobe-Request":"1", "X-Wardrobe-Queue":"1"});
        if (queuedWrites.has(endpoint)) init.headers["X-Wardrobe-Write-Id"] = init.headers["X-Wardrobe-Write-Id"] || global.crypto.randomUUID();
        if (session) init.headers["X-Wardrobe-Session"] = session;
        if (avatarId) init.headers["X-Wardrobe-Avatar"] = String(avatarId);
      }
    } else if (!init.method) init.method = "GET";
    var writeId = queuedWrites.has(endpoint) && !read && init.headers && init.headers["X-Wardrobe-Write-Id"];
    if (writeId) { rememberWrite(writeId, true); pendingWriteRequests++; inflightWrites.add(writeId); }
    try {
      var response, body;
      try { response = await fetch(url.href, init); if (!options.binary) body = await response.text(); }
      catch (error) {
        if (!read && queuedWrites.has(endpoint) && init.headers && init.headers['X-Wardrobe-Write-Id']) {
          clearTimeout(timer);
          return await waitForWrite(init.headers['X-Wardrobe-Write-Id']);
        }
        throw error;
      }
      if (options.binary) return response;
      var value;
      try { value = body ? JSON.parse(body) : null; }
      catch (_) {
        if (response.status === 202 && writeId) { clearTimeout(timer); if (options.onAccepted) try { options.onAccepted(writeId); } catch (_) {} return await waitForWrite(writeId); }
        var malformed = new Error(response.ok ? "Invalid server response" : body.slice(0, 240));
        malformed.status = response.status; throw malformed;
      }
      if (!response.ok) {
        var failure = new Error((value && (value.message || value.error)) || "Request failed (" + response.status + ")");
        failure.status = response.status;
        if (value && value.code) failure.code = value.code;
        // Any error status means Unity did not accept this write: never recover it later.
        if (writeId) rememberWrite(writeId, false);
        if (value && value.accepted === false) failure.accepted = false;
        // Unity reloaded (new session). Same avatar: re-sign and resend once, silently.
        if (!read && value && value.code === "session-changed" && value.session && !options._resent) {
          if (avatarId && value.avatarInstanceId && Number(value.avatarInstanceId) !== Number(avatarId)) { failure.code = "target-changed"; throw failure; }
          setSession(value.session);
          clearTimeout(timer);
          var again = Object.assign({}, options, {_resent:true, headers:Object.assign({}, options.headers)});
          if (writeId) again.headers["X-Wardrobe-Write-Id"] = global.crypto.randomUUID();
          return await request(path, again);
        }
        throw failure;
      }
      if (response.status === 202 && value && value.writeJob) {
        // Acceptance has its own timeout. Do not abort an accepted write after 45s.
        clearTimeout(timer);
        if (options.onAccepted) try { options.onAccepted(value.writeJob); } catch (_) {}
        return await waitForWrite(value.writeJob);
      }
      // The server answered from its last result because Unity was busy.
      if (value && typeof value === "object" && response.headers && response.headers.get("X-Wardrobe-Stale") === "1")
        try { Object.defineProperty(value, "stale", {value:true}); } catch (_) {}
      if (writeId) rememberWrite(writeId, false);
      return value;
    } finally {
      if (writeId) { pendingWriteRequests--; inflightWrites.delete(writeId); }
      clearTimeout(timer);
      if (upstream) upstream.removeEventListener("abort", relay);
    }
  }
  var sessionListeners = [], inflightWrites = new Set();
  function setSession(value) {
    if (!value || value === session) return;
    session = value;
    recoverWrites();
    sessionListeners.forEach(function(fn){try{fn(value);}catch(_){}});
  }
  var pendingWrites = 0, pendingWriteRequests = 0, writePolls = new Map();
  function rememberWrite(id, pending) {
    try {
      var ids = JSON.parse(global.localStorage.getItem('wardrobe.pendingWrites') || '[]');
      ids = ids.filter(function(value){return value !== id;});
      if (pending) ids.push(id);
      global.localStorage.setItem('wardrobe.pendingWrites', JSON.stringify(ids.slice(-256)));
    } catch (_) {}
  }
  function recoverWrites() {
    try {
      var ids = JSON.parse(global.localStorage.getItem('wardrobe.pendingWrites') || '[]');
      ids.forEach(function(id){if(inflightWrites.has(id))return;waitForWrite(id).catch(function(error){global.dispatchEvent(new CustomEvent('wardrobe-write-status', {detail:{pending:pendingWrites, error:error.message, id:id, recovered:true}}));});});
    } catch (_) {}
  }
  function waitForWrite(id) {
    if (writePolls.has(id)) return writePolls.get(id);
    var result = pollWrite(id); writePolls.set(id, result);
    result.then(function(){writePolls.delete(id);}, function(){writePolls.delete(id);});
    return result;
  }
  async function pollWrite(id) {
    pendingWrites++;
    global.dispatchEvent(new CustomEvent('wardrobe-write-status', {detail:{pending:pendingWrites}}));
    var started = Date.now(), deadline = started + 30 * 60 * 1000, polls = 0;
    try {
      while (Date.now() < deadline) {
        // Most edits finish in well under a second: check early, then settle at 500 ms.
        await new Promise(function(resolve){setTimeout(resolve, [120, 200, 300, 400][polls++] || 500);});
        var receipt;
        try { receipt = await request('/api/write_result?id=' + encodeURIComponent(id), {method:'GET',timeout:8000}); }
        catch (error) {
          // Receipts are saved before Unity accepts a write, so a missing one means it was never accepted.
          if (error.status === 409 && Date.now() - started > 10000) { rememberWrite(id, false); error.code = "not-accepted"; throw error; }
          continue;
        }
        if (receipt.state === 'completed') { rememberWrite(id, false); return receipt.result; }
        if (receipt.state === 'failed' || receipt.state === 'needs-review') { rememberWrite(id, false); throw new Error(receipt.error || 'Unity could not confirm the change.'); }
      }
      throw new Error('Write status is unconfirmed. Refresh and check Unity before retrying.');
    } finally {
      pendingWrites--;
      global.dispatchEvent(new CustomEvent('wardrobe-write-status', {detail:{pending:pendingWrites}}));
    }
  }
  function openDialog(node) {
    if (!savedFocus.has(node)) savedFocus.set(node, document.activeElement);
    node.setAttribute("aria-hidden", "false");
    requestAnimationFrame(function () { if (node.isConnected && node.getClientRects().length) node.focus({preventScroll:true}); });
  }
  function closeDialog(node) {
    node.setAttribute("aria-hidden", "true");
    var previous = savedFocus.get(node); savedFocus.delete(node);
    if (previous && previous.isConnected) previous.focus({preventScroll:true});
  }
  function visible(node) {
    if (!node.getClientRects().length || node.closest('[hidden],[inert]')) return false;
    var style = global.getComputedStyle(node);
    if (style.visibility === "hidden" || style.visibility === "collapse") return false;
    // A closed disclosure exposes only its first summary, including nested controls.
    for (var parent = node.parentElement; parent; parent = parent.parentElement) {
      if (parent.tagName !== "DETAILS" || parent.open) continue;
      var summary = Array.from(parent.children).find(function (child) { return child.tagName === "SUMMARY"; });
      if (!summary || !summary.contains(node)) return false;
    }
    return true;
  }
  function tabOrderIndex(node) {
    if (!node.hasAttribute("tabindex") && node.isContentEditable && !(node.parentElement && node.parentElement.isContentEditable)) return 0;
    return node.tabIndex;
  }
  function dialogTabStops(dialog) {
    var targets = Array.from(dialog.querySelectorAll('button,input,select,textarea,a[href],area[href],summary,iframe,object,embed,audio[controls],video[controls],[contenteditable],[tabindex]')).filter(function (node) {
      if (tabOrderIndex(node) < 0 || node.matches(':disabled') || !visible(node)) return false;
      // Only the first native summary is a tab stop unless explicitly opted in.
      if (node.tagName === "SUMMARY" && !node.hasAttribute("tabindex")) {
        var parent = node.parentElement;
        if (!parent || parent.tagName !== "DETAILS" || Array.from(parent.children).find(function (child) { return child.tagName === "SUMMARY"; }) !== node) return false;
      }
      return true;
    });
    targets = targets.filter(function (node) {
      if (node.tagName !== "INPUT" || node.type !== "radio" || !node.name) return true;
      var group = targets.filter(function (other) { return other.tagName === "INPUT" && other.type === "radio" && other.name === node.name && other.form === node.form && other.getRootNode() === node.getRootNode(); });
      // A radio group is one sequential stop. Keep its active member when no choice
      // is checked, since browsers enter an unchecked group differently in reverse.
      var selected = group.find(function (other) { return other.checked; }) || group.find(function (other) { return other === document.activeElement; }) || group[0];
      return node === selected;
    });
    return targets.map(function (node, index) { return {node:node,index:index}; }).sort(function (a, b) {
      var at = tabOrderIndex(a.node), bt = tabOrderIndex(b.node);
      return (at > 0 ? at : Infinity) - (bt > 0 ? bt : Infinity) || a.index - b.index;
    }).map(function (entry) { return entry.node; });
  }
  document.addEventListener("keydown", function (event) {
    if (event.key !== "Tab") return;
    var dialogs = Array.from(document.querySelectorAll('[role="dialog"][aria-modal="true"]'));
    var dialog = dialogs.filter(visible).pop();
    if (!dialog) return;
    var targets = dialogTabStops(dialog);
    if (!targets.length) { event.preventDefault(); dialog.focus(); return; }
    var index = targets.indexOf(document.activeElement);
    if (event.shiftKey && index <= 0) { event.preventDefault(); targets[targets.length-1].focus(); }
    else if (!event.shiftKey && (index < 0 || index === targets.length-1)) { event.preventDefault(); targets[0].focus(); }
  });
  global.WardrobeRuntime = {localize:function(key,fallback){var value=translate(key);return value===key?fallback:value;},setLanguage:function(code,t){language=code||"en";translate=t||translate;},text:text,escape:escape,stored:stored,store:store,reconcile:reconcile,request:request,pendingWrites:function(){return pendingWriteRequests+pendingWrites;},onSession:function(fn){sessionListeners.push(fn);},setContext:function(value,id){var previous=session;session=value||"";avatarId=id||0;if(session&&previous!==session)recoverWrites();},openDialog:openDialog,closeDialog:closeDialog};
})(window);

/* Update checks run in the browser, never on Unity's editor thread. */
(function (global) {
  'use strict';
  var listing = 'https://gryphprime.github.io/avatar-wardrobe-vpm/index.json';
  var key = 'wardrobe.vpm.update.v1', ttl = 6 * 60 * 60 * 1000;
  var nextCheck = 0, flight = null, latest = '', current = '', translate = null;
  function parse(version) {
    var m = /^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-([0-9A-Za-z.-]+))?(?:\+[0-9A-Za-z.-]+)?$/.exec(version || '');
    return m ? {numbers:m.slice(1,4).map(Number), prerelease:m[4] || ''} : null;
  }
  function newer(candidate, installed) {
    var a = parse(candidate), b = parse(installed);
    if (!a || !b || a.prerelease) return false;
    for (var i=0; i<3; i++) if (a.numbers[i] !== b.numbers[i]) return a.numbers[i] > b.numbers[i];
    return !!b.prerelease;
  }
  function paint() {
    var node = document.getElementById('wardrobeUpdate');
    if (!node) return;
    node.hidden = !newer(latest, current);
    if (!node.hidden) {
      node.textContent = translate('update.available');
      node.title = translate('update.hint', current, latest);
    }
  }
  function refresh(version, t) {
    current = version || ''; translate = t;
    if (!parse(current)) { paint(); return; }
    if (!nextCheck) {
      try {
        var cached = JSON.parse(localStorage.getItem(key));
        if (cached && parse(cached.latest) && cached.checkedAt <= Date.now() && Date.now()-cached.checkedAt < ttl) {
          latest = cached.latest; nextCheck = cached.checkedAt + ttl;
        }
      } catch (_) { /* Storage may be disabled. */ }
    }
    paint();
    if (flight || Date.now() < nextCheck) return flight;
    // Failed checks remain quiet and retry after an hour rather than on every state poll.
    nextCheck = Date.now() + 60 * 60 * 1000;
    var controller = new AbortController(), timer = setTimeout(function(){controller.abort();},8000);
    flight = fetch(listing, {signal:controller.signal, credentials:'omit', referrerPolicy:'no-referrer'})
      .then(function(response){if (!response.ok) throw Error('Update check unavailable'); return response.json();})
      .then(function(data){
        var entry = data.packages && data.packages['dev.gryphprime.avatar-wardrobe'];
        if (!entry || !entry.versions) throw Error('No package versions');
        var best = '';
        Object.keys(entry.versions).forEach(function(v){
          var manifest = entry.versions[v], parsed = parse(v);
          if (!parsed || parsed.prerelease || !manifest || manifest.version !== v || manifest.name !== 'dev.gryphprime.avatar-wardrobe' || manifest['vrc-get.yanked']) return;
          if (!best || newer(v,best)) best=v;
        });
        if (!best) throw Error('No regular package versions');
        latest=best; nextCheck=Date.now()+ttl;
        try { localStorage.setItem(key,JSON.stringify({latest:latest,checkedAt:Date.now()})); } catch (_) {}
        paint();
      }).catch(function(){ /* Offline checks must not disturb the wardrobe. */ })
      .finally(function(){clearTimeout(timer);flight=null;});
    return flight;
  }
  global.WardrobeUpdates = {refresh:refresh, newer:newer};
})(window);
