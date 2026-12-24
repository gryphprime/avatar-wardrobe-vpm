#!/usr/bin/env python3
"""Mock Avatar Wardrobe server for the browser checks in this folder.

Serves the real files from Web/ and fakes the API. Requests that Unity would answer on the
editor main thread are serialized through one lock with timings measured on a real project,
so redundant requests queue up the same way they do in the editor.

  python3 -I mock_server.py --web ../../Web [--img DIR] [--port 8791] [--latency 1.0] [--write-ms 400]

Queued writes behave like Unity's: 202 + a receipt id, applied one at a time on a worker
(--write-ms each), polled through /api/write_result. Test hooks:
  POST /mock/reload       new session (writes signed with the old one get the 409 Unity sends)
  POST /mock/busy?ms=N    writes and main-thread reads stall for N ms (Unity importing, compiling or applying)
  POST /mock/forget_look?id=X  drops a look and what it wears (test cleanup)
"""
import argparse, hashlib, json, threading, time, urllib.parse
from http.server import ThreadingHTTPServer, BaseHTTPRequestHandler
from pathlib import Path

ap = argparse.ArgumentParser()
ap.add_argument('--web', required=True)
ap.add_argument('--img', default='')
ap.add_argument('--port', type=int, default=8791)
ap.add_argument('--latency', type=float, default=1.0, help='scale for simulated main-thread time (0 disables)')
ap.add_argument('--looks', type=int, default=-1, help='keep only the first N looks')
ap.add_argument('--write-ms', type=int, default=400, help='time Unity spends applying each queued write')
args = ap.parse_args()
WEB = Path(args.web).resolve()
IMG = Path(args.img) if args.img else None

# Main-thread cost per endpoint (seconds), measured against a real Unity project (454 families, 36 looks).
COST = {'/api/state': .045, '/api/families': .08, '/api/installed': .165, '/api/family': .06, '/api/prefab_presets': .03,
        '/api/menu_groups': .03, '/api/item_parts': .08, '/api/batch_state': .05, '/api/shops': .02, '/api/organization': .02}
MAIN = threading.Lock()
def main_thread(path):
    cost = COST.get(path, .015 if path.startswith('/api/') and path not in ('/api/thumb', '/api/active') else 0) * args.latency
    if cost:
        with MAIN:
            # Like Unity: while a change is being applied, main-thread reads wait for it.
            while time.time() < STATE['busyUntil']: time.sleep(.05)
            time.sleep(cost)

def gid(name): return hashlib.md5(name.encode()).hexdigest()
IMGS = sorted(p.stem for p in IMG.glob('*.webp') if not p.name.startswith('._')) if IMG and IMG.is_dir() else []
STEMS = IMGS or ['p%02d' % i for i in range(24)]
SHOPS = ['CYCR', 'Moonlit', 'Atelier Nemu', 'KAMI Works', 'Rosemary', 'EXTENSION CLOTHING · 黒装束 official store']
FAMILIES = []
for i in range(96):
    stem = STEMS[i % len(STEMS)]
    name = stem.replace('_', ' ').title() + ('' if i < len(STEMS) else ' %d' % (i // len(STEMS) + 1))
    nv = 1 + (i % 4)
    if i == 1: name, nv = 'Daily Dolphin', 24                       # many variants: stresses the variant strip
    if i == 2: name = 'Advanced Hand Gesture Visualizer For Every Base Avatar'   # long name: stresses truncation
    variants = [{'guid': gid(name + str(k)), 'img': STEMS[(i + k) % len(STEMS)], 'variant': 'Variant %02d' % (k + 1) if nv > 1 else 'Default'} for k in range(nv)]
    FAMILIES.append({'id': gid('fam' + name), 'name': name, 'shop': SHOPS[i % len(SHOPS)], 'compat': 2 if i % 9 == 8 else (1 if i % 3 else 0),
                     'variants': variants, 'category': 'hair' if i % 5 == 1 else 'outfit', 'tags': ['t1'] if i % 5 == 0 else []})
THUMBS = {v['guid']: v['img'] for f in FAMILIES for v in f['variants']}
VARIANT = {v['guid']: (f, v) for f in FAMILIES for v in f['variants']}
LOOK_NAMES = ['First', 'Frost Maid', 'Urban Dolly', 'Nascent', "Lily's Whisper", 'Kiramei', 'Bikini', 'Breakpoint', 'UrbanDrop', 'midnight', 'sg',
              'tech mesh', 'yakimochi', 'rider', 'hansori', 'useable', 'arowen', 'Combo1', 'Sleep', 'Nova', 'stella', 'dolphin', 'dive vibe',
              'black cat', 'everafter', 'Combo2', 'astraea', 'umbra', 'lounge', 'ace bunny', 'street chic', 'salt line', 'amakoi', 'qingtian',
              'marquise', 'cyborg']
LOOKS = [(gid(n)[:6], n) for n in (LOOK_NAMES if args.looks < 0 else LOOK_NAMES[:args.looks])]
STATE = {'mode': 'multi-avatar', 'selected': LOOKS[0][0] if LOOKS else 'common', 'installed': [], 'job': None, 'rev': 0, 'session': 's1', 'busyUntil': 0, 'nextId': 1000}

def wear(fi, k, target):
    f = FAMILIES[fi]; v = f['variants'][k]; STATE['nextId'] += 1
    STATE['installed'].append({'instanceId': STATE['nextId'], 'setupWarning': '', 'path': 'Outfits/%s/%s' % (target, f['name']),
                               'guid': v['guid'], 'family': f['name'], 'variant': v['variant'], 'familyId': f['id'], 'target': target, 'targetName': ''})
    STATE['rev'] += 1
for idx, (lid, _) in enumerate(LOOKS):
    for j in range(1 + (idx * 3) % 5):
        fi = (idx * 7 + j * 3 + 3) % len(FAMILIES); wear(fi, j % len(FAMILIES[fi]['variants']), lid)
if len(LOOKS) > 1: wear(1, 5, LOOKS[1][0])
for j in range(3): wear(40 + j, 0, 'common')

# Unity's queued writes: receipt saved on acceptance, applied in order on one worker.
QUEUED = {'/api/install', '/api/preset_remove_item', '/api/workflow', '/api/item_settings', '/api/preset_save', '/api/preset_delete',
          '/api/menu_groups', '/api/item_parts', '/api/preset_show', '/api/preset_include', '/api/batch_preset_config', '/api/looks_copy'}
# Per-look upload settings that writes change (include, platforms, avatar ID), like Unity's project data.
CONF = {}; GROUPS = {}
RECEIPTS = {}; WRITES = []; WRITE_CV = threading.Condition()
def write_worker():
    while True:
        with WRITE_CV:
            while not WRITES: WRITE_CV.wait()
            wid, p, q = WRITES.pop(0)
        while time.time() < STATE['busyUntil']: time.sleep(.05)
        RECEIPTS[wid]['state'] = 'running'
        time.sleep(args.write_ms / 1000)
        with MAIN:
            try: RECEIPTS[wid].update(state='completed', result=apply_write(p, q))
            except Exception as e: RECEIPTS[wid].update(state='failed', error=str(e))
threading.Thread(target=write_worker, daemon=True).start()

def apply_write(p, q):
    target = q.get('target') or 'common'
    if p == '/api/install':
        f, v = VARIANT[q['guid']]
        if q.get('switch') == '1':
            worn = [x for x in STATE['installed'] if x['target'] == target]
            old = next((x for x in worn if str(x['instanceId']) == q.get('replaceId')), None) or next((x for x in worn if x['guid'] == q.get('replaceGuid')), None)
            if old: STATE['installed'].remove(old)
        wear(FAMILIES.index(f), f['variants'].index(v), target)
        if target != 'common': STATE['selected'] = target
        return {'ok': 1, 'message': 'Wearing ' + f['name']}
    if p == '/api/preset_remove_item':
        worn = [x for x in STATE['installed'] if x['guid'] == q.get('guid') and x['target'] == target]
        it = next((x for x in worn if str(x['instanceId']) == q.get('instanceId')), None) or (worn[-1] if worn and q.get('latest') == '1' else None)
        if not it: return {'ok': 0, 'message': 'This prefab is not installed in the selected preset.'}
        STATE['installed'].remove(it); STATE['rev'] += 1
        return {'ok': 1, 'message': 'Removed'}
    if p == '/api/workflow':
        if 'selected' in q: STATE['selected'] = q['selected']
        if 'mode' in q: STATE['mode'] = q['mode']
        return {'ok': 1}
    if p == '/api/preset_save' and q.get('op') != 'save':
        if q.get('id'):
            for i, (a, b) in enumerate(LOOKS):
                if a == q['id']: LOOKS[i] = (a, q.get('name', b))
            return {'ok': 1}
        nid = gid(q.get('name', '') + str(time.time()))[:6]; LOOKS.append((nid, q.get('name', 'Look')))
        if q.get('select') != '0': STATE['selected'] = nid  # like Unity in multi-avatar mode
        return {'ok': 1, 'id': nid}
    if p == '/api/preset_delete':
        LOOKS[:] = [x for x in LOOKS if x[0] != q.get('id')]; return {'ok': 1, 'message': 'Deleted'}
    if p == '/api/looks_copy':
        r = copy_review(q); items = sum(len(l['items']) for l in r['looks']); missing = sum(1 for l in r['looks'] for i in l['items'] if i['status'] == 'missing')
        return {'ok': 1, 'target': r['target'], 'targetId': 456, 'looks': len(r['looks']), 'items': items - missing, 'missing': missing,
                'variants': sum(1 for l in r['looks'] for i in l['items'] if i['status'] == 'variant'), 'settingsSkipped': 0}
    if p == '/api/preset_include':
        for i in (q['ids'].split('\n') if q.get('ids') else [q.get('id', '')]): CONF.setdefault(i, {})['include'] = 1 if q.get('include') == '1' else 0
        return {'ok': 1}
    if p == '/api/batch_preset_config':
        c = CONF.setdefault(q.get('id', ''), {})
        for k in ('win', 'and', 'ios'):
            if k in q: c[k] = 1 if q[k] == '1' else 0
        if 'blueprint' in q: c['blueprintId'] = q['blueprint']
        return {'ok': 1}
    if p == '/api/menu_groups' and q.get('op'):
        gs = GROUPS.setdefault(q.get('id') or 'common', [{'id': 'g1', 'name': 'Outfits', 'paths': [x['path'] for x in installed_in(q.get('id') or 'common')]}, {'id': 'g2', 'name': 'Accessories', 'paths': []}])
        op, g = q.get('op'), next((x for x in gs if x['id'] == q.get('group')), None)
        if op == 'save':
            if not g: g = {'id': 'g%d' % int(time.time() * 1000), 'name': '', 'paths': []}; gs.append(g)
            g['name'] = q.get('name', '')
        elif op == 'delete' and g: gs.remove(g)
        elif op == 'assign':
            for x in gs: x['paths'] = [y for y in x['paths'] if y != q.get('item')]
            if g: g['paths'].append(q.get('item'))
        return {'ok': 1, 'id': g['id'] if g else '', 'groups': gs}
    return {'ok': 1, 'message': 'ok'}

# Look copy review: every third item needs another variant, every seventh has none for the target.
def copy_review(q):
    names = dict(LOOKS); looks = []
    for lid in [x for x in q.get('ids', '').split('\n') if x in names]:
        items = []
        for n, x in enumerate(installed_in(lid)):
            st = 'missing' if n % 7 == 6 else 'variant' if n % 3 == 2 else 'same'
            items.append({'name': x['family'], 'variant': 'Summer' if st == 'variant' else x['variant'], 'status': st, 'guid': x['guid']})
        looks.append({'id': lid, 'name': names[lid], 'exists': 1 if names[lid] in ('First',) else 0, 'items': items})
    return {'ok': 1, 'message': '', 'target': 'Mayo Summer', 'looks': looks}

def installed_in(target): return [x for x in STATE['installed'] if (x['target'] or 'common') == target]
def fam_row(f, target):
    worn = {x['guid'] for x in installed_in(target)}
    return {'id': f['id'], 'name': f['name'], 'variants': len(f['variants']), 'thumb': f['variants'][0]['guid'], 'shop': f['shop'], 'product': f['name'],
            'compat': f['compat'], 'compatText': ['✓ Compatible', 'Likely compatible', 'Not compatible'][f['compat']], 'compatibleOverride': False,
            'installed': 1 if any(v['guid'] in worn for v in f['variants']) else 0, 'variantGuids': [v['guid'] for v in f['variants']],
            'category': f['category'], 'tags': f['tags']}

def placeholder(guid):
    hue = int(guid[:2], 16) * 360 // 256
    return ('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256"><rect width="256" height="256" fill="#000"/>'
            '<rect x="98" y="40" width="60" height="60" rx="30" fill="hsl(%d 30%% 60%%)"/><path d="M70 230 98 110h60l28 120z" fill="hsl(%d 25%% 45%%)"/></svg>' % (hue, hue)).encode()

# Pictures of looks (Upload/OutfitThumbnails.cs, Upload/OutfitPhotos.cs). The first look uses the user's own cropped
# picture, some have taken photos, the rest have none.
STUDIO = {'framing': 'bust', 'camera': '', 'yaw': 0, 'pitch': 0, 'roll': 0, 'panX': 0, 'panY': 0, 'zoom': 1, 'fov': 24, 'bg': 'gradient', 'color': '#4B4C57', 'color2': '#17171B',
          'bgImage': '', 'light': 'soft', 'lightYaw': 0, 'lightPower': 1, 'pose': 'stand', 'poseTime': 0, 'hands': '', 'face': ''}
THUMB = {'default': {'source': 'auto', 'update': 'keep', 'camera': '', 'original': '', 'photos': [], 'studio': None}}
FILES = {}
CAMERAS = [{'id': 'cam1', 'reference': 'iid:1', 'name': 'Thumbnail Camera', 'path': 'MAYO_Kaihen (2)/Thumbnail Camera', 'underAvatar': 1},
           {'id': '', 'reference': 'iid:2', 'name': 'Main Camera', 'path': 'Main Camera', 'underAvatar': 0}]
LINKS = {}
def settings_of(look_id):
    return THUMB.setdefault(look_id, {'source': '', 'update': '', 'camera': '', 'original': '', 'photos': [], 'studio': None})
def thumb_plan(look_id):
    own = THUMB.get(look_id); inherited = look_id != 'default' and (not own or not own['source'])
    base = THUMB['default'] if inherited else own
    now = next((p for p in base['photos'] if p['file'] == base['original']), {})
    return {'source': base['source'], 'update': base['update'] or 'keep', 'camera': base['camera'], 'original': base['original'], 'inherited': int(inherited),
            'cropX': now.get('cropX', .5), 'cropY': now.get('cropY', .5), 'cropZoom': now.get('cropZoom', 1)}
def cover_of(look_id):
    own = THUMB.get(look_id)
    if not own or not own['photos']: return {}
    p = next((x for x in own['photos'] if x['file'] == own['original']), own['photos'][-1])
    return {'cover': p['file'], 'coverX': p['cropX'], 'coverY': p['cropY'], 'coverZoom': p['cropZoom'], 'ownPicture': int(p['own'] and own['source'] == 'image')}
def wide_image(w, h, label):
    return ('<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="0 0 %d %d"><defs><linearGradient id="g" x1="0" x2="1">'
            '<stop offset="0" stop-color="#3b2a5c"/><stop offset="1" stop-color="#c46a8a"/></linearGradient></defs><rect width="%d" height="%d" fill="url(#g)"/>'
            '<circle cx="%d" cy="%d" r="%d" fill="#f2d43d"/><text x="40" y="%d" font-size="64" fill="#fff" font-family="sans-serif">%s</text></svg>'
            % (w, h, w, h, w, h, w // 2, h // 2, h // 5, h - 50, label)).encode()
# A drawn character that reacts to the studio settings, so framing, pose, light and background can be checked without Unity.
ARMS = {'stand': ((-34, 128), (-30, 176)), 'hips': ((-66, 124), (-30, 152)), 'wave': ((-62, 104), (-74, 44)), 'cheer': ((-52, 52), (-64, 0)), 'paws': ((-48, 124), (-26, 82)),
        'shy': ((-42, 132), (-6, 166)), 'think': ((-44, 132), (-10, 74)), 'salute': ((-68, 72), (-24, 28)), 'reach': ((-52, 112), (-78, 100)), 'peace': ((-54, 116), (-46, 52))}
def character(look_id, s):
    s = dict(STUDIO, **(s or {})); hue = int(gid(look_id)[:2], 16) * 360 // 256
    skin, hair, cloth = '#f3d3c4', 'hsl(%d 38%% 38%%)' % ((hue + 40) % 360), 'hsl(%d 46%% 58%%)' % hue
    pose = s['pose'] if s['pose'] in ARMS else 'stand'; one = pose in ('wave', 'peace', 'salute', 'reach', 'think')
    def arm(side, a):
        (ex, ey), (hx, hy) = a
        return '<path d="M%g 92 L%g %g L%g %g" fill="none" stroke="%s" stroke-width="15" stroke-linecap="round" stroke-linejoin="round"/><circle cx="%g" cy="%g" r="8" fill="%s"/>' % (side * 28, side * -ex, ey, side * -hx, hy, cloth, side * -hx, hy, skin)
    turn = max(-1, min(1, ((s['yaw'] + 180) % 360 - 180) / 90)); smile = s['face'] == 'clip:smile'; eyes = 'M-17 34q6 -8 12 0M5 34q6 -8 12 0' if smile else ''
    face = ('<path d="%s" stroke="#4a3038" stroke-width="3" fill="none" stroke-linecap="round"/>' % eyes) if eyes else '<ellipse cx="-11" cy="34" rx="4.5" ry="7" fill="#4a3038"/><ellipse cx="11" cy="34" rx="4.5" ry="7" fill="#4a3038"/>'
    mouth = {'clip:smile': 'M-6 47q6 8 12 0', 'clip:angry': 'M-6 51q6 -7 12 0', 'clip:surprised': 'M-3 49a3 4 0 1 0 6 0a3 4 0 1 0 -6 0'}.get(s['face'], 'M-4 49q4 3 8 0')
    body = ('<path d="M-46 24C-50 -30 50 -30 46 24L52 120Q0 96 -52 120Z" fill="%s"/>' % hair + '<rect x="-14" y="150" width="12" height="104" rx="6" fill="%s"/><rect x="4" y="150" width="12" height="104" rx="6" fill="%s"/>' % (skin, skin)
            + '<path d="M-30 84H30L54 186Q0 202 -54 186Z" fill="%s"/>' % cloth + arm(1, ARMS['stand'] if one else ARMS[pose]) + arm(-1, ARMS[pose])
            + '<g transform="translate(%g 0) rotate(%g 0 30)">' % (turn * 10, 7 if pose in ('peace', 'paws', 'wave') else 0) + '<ellipse cx="0" cy="32" rx="34" ry="34" fill="%s"/>' % skin + '<g transform="translate(%g 0)">%s<path d="%s" stroke="#a4525f" stroke-width="2.6" fill="none"/></g>' % (turn * 14, face, mouth)
            + '<path d="M-38 34C-40 -16 40 -16 38 34Q24 8 0 12Q-22 8 -38 34Z" fill="%s"/></g>' % hair)
    span, mid = {'face': (92, 26), 'bust': (170, 58), 'body': (330, 108)}.get(s['framing'], (230, 80)); span = span / s['zoom'] * (1 + (s['fov'] - 24) / 400)
    cx, cy = s['panX'] * span / 2, mid - s['panY'] * span / 2 + s['pitch'] * .3
    tint = {'studio': ('#fff', .06), 'dramatic': ('#0b1030', .5), 'warm': ('#ff9d4d', .25), 'neon': ('#b43cff', .3), 'scene': ('#fff', 0)}.get(s['light'], ('#fff', 0)); dark = max(0, min(.7, (1 - s['lightPower']) * .7))
    if s['framing'] == 'camera': bg = '<rect width="1200" height="900" fill="#6f8c7a"/><rect y="620" width="1200" height="280" fill="#46584d"/>'
    elif s['bg'] == 'image' and s['bgImage']: bg = '<rect width="1200" height="900" fill="#345"/><circle cx="900" cy="200" r="120" fill="#fd8"/>'
    elif s['bg'] == 'color': bg = '<rect width="1200" height="900" fill="%s"/>' % s['color']
    else: bg = '<defs><linearGradient id="b" x2="0" y2="1"><stop stop-color="%s"/><stop offset="1" stop-color="%s"/></linearGradient></defs><rect width="1200" height="900" fill="url(#b)"/>' % (s['color'], s['color2'])
    k = 900 / span
    return ('<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="900" viewBox="0 0 1200 900">%s<g transform="rotate(%g 600 450) translate(%g %g) scale(%g) scale(%g 1)">%s</g><rect width="1200" height="900" fill="%s" opacity="%g"/><rect width="1200" height="900" fill="#000" opacity="%g"/></svg>'
            % (bg, s['roll'], 600 - cx * k, 450 - cy * k, k, 1 - abs(turn) * .25, body, tint[0], tint[1], dark)).encode()
def store_photo(data): name = '%032x.jpg' % (len(FILES) + 1 + int(time.time() * 1000)); FILES[name] = data; return name
def use_photo(own, photo): own.update(source='image', update='always', original=photo['file'])
def add_photo(look_id, data, own=False, studio=None, crop=(.5, .5, 1)):
    st = settings_of(look_id); photo = {'file': store_photo(data), 'own': int(own), 'taken': '2026-12-23 21:%02d' % (len(FILES) % 60), 'studio': json.dumps(studio or STUDIO), 'cropX': crop[0], 'cropY': crop[1], 'cropZoom': crop[2]}
    st['photos'].append(photo); return photo

class H(BaseHTTPRequestHandler):
    protocol_version = 'HTTP/1.1'
    def log_message(self, *a): pass
    def send(self, code, body, mime='application/json'):
        if not isinstance(body, (bytes, bytearray)): body = json.dumps(body).encode(); mime = 'application/json'
        self.send_response(code); self.send_header('Content-Type', mime); self.send_header('Content-Length', str(len(body)))
        self.send_header('Cache-Control', 'no-store'); self.end_headers(); self.wfile.write(body)
    def do_POST(self):
        n = int(self.headers.get('Content-Length') or 0)
        if n: self.rfile.read(n)
        u = urllib.parse.urlsplit(self.path); q = {k: v[-1] for k, v in urllib.parse.parse_qs(u.query, keep_blank_values=True).items()}; p = u.path
        if p == '/mock/reload': STATE['session'] = 's%d' % (int(STATE['session'][1:]) + 1); return self.send(200, {'ok': 1, 'session': STATE['session']})
        if p == '/mock/forget_look':
            LOOKS[:] = [x for x in LOOKS if x[0] != q.get('id')]
            STATE['installed'] = [x for x in STATE['installed'] if x['target'] != q.get('id')]; STATE['rev'] += 1
            return self.send(200, {'ok': 1})
        if p == '/mock/busy': STATE['busyUntil'] = time.time() + int(q.get('ms', '3000')) / 1000; return self.send(200, {'ok': 1})
        session = self.headers.get('X-Wardrobe-Session')
        if p.startswith('/api/') and session and session != STATE['session'] and p != '/api/active':
            return self.send(409, {'code': 'session-changed', 'message': 'The Unity session changed. Refresh the wardrobe before editing.', 'session': STATE['session'], 'avatarInstanceId': 123})
        wid = self.headers.get('X-Wardrobe-Write-Id')
        if p in QUEUED and wid and self.headers.get('X-Wardrobe-Queue') == '1' and not (p == '/api/menu_groups' and not q.get('op')):
            with WRITE_CV:
                if wid not in RECEIPTS:
                    RECEIPTS[wid] = {'state': 'queued', 'result': None, 'error': ''}; WRITES.append((wid, p, q)); WRITE_CV.notify()
            return self.send(202, {'writeJob': wid, 'state': 'queued'})
        self.do_GET()
    def do_GET(self):
        u = urllib.parse.urlsplit(self.path); q = {k: v[-1] for k, v in urllib.parse.parse_qs(u.query, keep_blank_values=True).items()}; p = u.path
        static = {'/': 'wardrobe.html', '/v2': 'wardrobe-v2.html', '/v2/': 'wardrobe-v2.html', '/lang.json': 'lang.json'}
        if p in static or (p.endswith(('.js', '.css')) and '..' not in p and (WEB / p[1:]).is_file()):
            f = WEB / (static.get(p) or p[1:])
            return self.send(200, f.read_bytes(), {'.html': 'text/html', '.js': 'application/javascript', '.css': 'text/css', '.json': 'application/json'}[f.suffix])
        if p == '/api/write_result':
            r = RECEIPTS.get(q.get('id', ''))
            if not r: return self.send(409, b'Write receipt unavailable after a restart or expiry.', 'text/plain')
            return self.send(200, {'state': r['state'], 'result': r['result'], 'error': r['error']})
        main_thread(p)
        target = q.get('target') or 'common'
        if p == '/api/state':
            return self.send(200, {'ok': 1, 'wardrobeMode': STATE['mode'], 'selectedPreset': STATE['selected'], 'workflowPresets': [{'id': a, 'name': b} for a, b in LOOKS],
                'sdkLoggedIn': True, 'sdkUploadReady': True, 'wardrobeVersion': '1.0.29', 'avatarInstanceId': 123, 'projectPath': '/x/Mayo', 'scenePath': 'Assets/mayo.unity',
                'sceneTargets': [{'id': 123, 'name': 'MAYO_Kaihen (2)', 'scene': 'Assets/mayo.unity'}, {'id': 456, 'name': 'Mayo Summer', 'scene': 'Assets/summer.unity'}],
                'avatarName': 'MAYO_Kaihen (2)', 'avatarLabel': 'MAYO_Kaihen (2)', 'avatarGuid': 'g1', 'session': STATE['session'], 'epoch': 'e1', 'previewEpoch': 1,
                'installedKey': 'i%d' % STATE['rev'], 'outfits': 7059, 'families': len(FAMILIES), 'indexing': 0, 'dirty': 0, 'hiBaked': 6936, 'hiTotal': 7059,
                'baseAvatars': [{'guid': 'b1', 'name': 'Mayo', 'path': 'Assets/Mayo.prefab'}], 'avatarBaseEditable': True, 'ai': 0})
        if p == '/api/looks_copy_review': return self.send(200, copy_review(q))
        if p == '/api/installed': return self.send(200, {'items': STATE['installed'], 'projectId': 'p1', 'avatarId': 'a1', 'avatarName': 'Mayo'})
        if p == '/api/families':
            rows = FAMILIES
            if q.get('filter') == 'compatible': rows = [f for f in rows if f['compat'] < 2]
            if q.get('filter') == 'installed':
                worn = {x['guid'] for x in installed_in(target)}; rows = [f for f in rows if any(v['guid'] in worn for v in f['variants'])]
            if q.get('category'): rows = [f for f in rows if f['category'] == q['category']]
            if q.get('search'): rows = [f for f in rows if q['search'].lower() in f['name'].lower()]
            page, size = int(q.get('page', 0)), int(q.get('pageSize', 60)); total = len(rows)
            return self.send(200, {'total': total, 'page': page, 'pageSize': size, 'pageCount': max(1, -(-total // size)), 'items': [fam_row(f, target) for f in rows[page * size:(page + 1) * size]]})
        if p == '/api/family':
            f = next((x for x in FAMILIES if x['id'] == q.get('id')), None)
            if not f: return self.send(404, {'ok': 0, 'message': 'Not found'})
            worn = {x['guid'] for x in installed_in(target)}
            return self.send(200, {'id': f['id'], 'name': f['name'], 'shop': f['shop'], 'tags': f['tags'], 'hidden': 0, 'folder': 'Assets/' + f['shop'],
                'variants': [{'guid': v['guid'], 'variant': v['variant'], 'colorway': '', 'shop': f['shop'], 'product': f['name'], 'source': 'Assets/%s/%s.prefab' % (f['shop'], f['name']),
                              'compat': f['compat'], 'compatText': ['✓ Compatible', 'Likely compatible', 'Not compatible'][f['compat']], 'installed': 1 if v['guid'] in worn else 0,
                              'setup': 1, 'confidence': 'high', 'mats': ['Body', 'Cloth'], 'parts': ['Jacket', 'Skirt'], 'assetVersion': 'v1'} for v in f['variants']]})
        if p == '/api/prefab_presets':
            out = {}
            for x in STATE['installed']:
                if x['guid'] != q.get('guid'): continue
                t = x['target'] or 'common'; e = out.setdefault(t, {'id': t, 'name': t, 'paths': [], 'instanceIds': [], 'partToggles': 1, 'partTogglesMixed': 0})
                e['paths'].append(x['path']); e['instanceIds'].append(x['instanceId'])
            return self.send(200, {'presets': list(out.values())})
        if p == '/api/menu_groups': return self.send(200, {'ok': 1, 'groups': GROUPS.get(q.get('id') or 'common') or [{'id': 'g1', 'name': 'Outfits', 'paths': [x['path'] for x in installed_in(q.get('id') or 'common')]}, {'id': 'g2', 'name': 'Accessories', 'paths': []}], 'id': 'g3'})
        if p == '/api/item_parts':
            if q.get('op') == 'save': return self.send(200, {'ok': 1, 'message': 'Applied to the avatar.'})
            return self.send(200, {'ok': 1, 'parts': [{'key': '', 'name': 'Base', 'worn': 1, 'shapes': [{'mesh': 'Body', 'shape': 'Shrink_Chest', 'value': 100, 'delete': 0}]},
                {'key': 'dress', 'name': 'Dress', 'worn': 1, 'toggle': 1, 'shapes': [{'mesh': 'Body', 'shape': 'Hide_Belly', 'value': 0, 'delete': 1}]},
                {'key': 'shoes', 'name': 'Shoes', 'worn': 1, 'toggle': 1, 'shapes': []}, {'key': 'gloves', 'name': 'Gloves', 'worn': 0, 'toggle': 1, 'shapes': []}],
                'sliders': [], 'meshes': [{'path': 'Body', 'name': 'Body', 'shapes': ['Shrink_Chest', 'Hide_Belly', 'Foot_Heel']}], 'itemMeshes': [], 'sync': 1, 'syncCandidates': 12, 'copies': 1})
        if p == '/api/workflow': return self.send(200, apply_write(p, q))
        if p == '/api/shops': return self.send(200, {'items': [{'name': s, 'count': 12} for s in SHOPS]})
        if p == '/api/organization': return self.send(200, {'ok': 1, 'tags': [{'id': 't1', 'name': 'Gothic', 'color': '#a487de', 'count': 4}], 'hiddenPaths': [], 'hiddenCount': 0})
        if p == '/api/thumb':
            g = q.get('guid', ''); img = THUMBS.get(g)
            if img and IMGS: return self.send(200, (IMG / (img + '.webp')).read_bytes(), 'image/webp')
            return self.send(200, placeholder(g), 'image/svg+xml') if img else self.send(404, {'ok': 0})
        if p in ('/api/install', '/api/preset_remove_item', '/api/preset_save', '/api/preset_delete') and self.command == 'POST':
            return self.send(200, apply_write(p, q))
        look = q.get('id', '')
        if p == '/api/look_shot':
            if q.get('fresh'): time.sleep(.25 * args.latency)
            return self.send(200, character(look, json.loads(q['s'])), 'image/svg+xml')
        if p == '/api/look_photo': return self.send(200, FILES[q['file']], 'image/svg+xml') if q.get('file') in FILES else self.send(404, {'ok': 0, 'message': 'This photo is no longer in the album.'})
        if p == '/api/look_thumb':
            plan, own = thumb_plan(look), THUMB.get(look) or {'photos': [], 'studio': None}
            return self.send(200, dict(plan, ok=1, id=look, name=dict(LOOKS).get(look, ''), isNew=0, defSource=THUMB['default']['source'], defUpdate=THUMB['default']['update'], cameras=CAMERAS,
                photos=[dict(x, current=int(plan['source'] == 'image' and x['file'] == plan['original'])) for x in own['photos']],
                studio={'settings': json.dumps(own['studio'] or THUMB['default']['studio'] or STUDIO), 'saved': int(bool(own['studio'])), 'poses': ['stand', 'hips', 'wave', 'peace', 'cheer', 'paws', 'shy', 'think', 'salute', 'reach'],
                        'hands': ['relaxed', 'open', 'fist', 'peace', 'point', 'thumbsup', 'rock', 'gun'], 'lights': ['soft', 'studio', 'dramatic', 'warm', 'neon', 'scene'],
                        'faces': [{'id': 'clip:' + n, 'name': n.title()} for n in ('smile', 'angry', 'surprised', 'blink', 'wink', 'sad', 'cat', 'tongue', 'pout', 'sleepy', 'shocked_very_long_expression_name', 'love')]}))
        if p == '/api/look_photo_take':
            time.sleep(.35 * args.latency); own = settings_of(look); old = next((x for x in own['photos'] if x['file'] == q.get('retake')), None)
            if q.get('retake') and not old: return self.send(200, {'ok': 0, 'message': 'This photo is no longer in the album.'})
            studio = json.loads(q['s']) if q.get('s') else json.loads(old['studio']) if old else own['studio'] or THUMB['default']['studio'] or STUDIO
            mine = any(x['own'] and x['file'] == own['original'] for x in own['photos']) and own['source'] == 'image'
            photo = add_photo(look, character(look, studio), False, studio); use = own['original'] == q['retake'] if old else not mine
            if old: own['photos'].remove(photo); own['photos'][own['photos'].index(old)] = photo
            else: own['studio'] = studio
            if use: use_photo(own, photo)
            return self.send(200, {'ok': 1, 'file': photo['file'], 'used': int(use), 'message': ''})
        if p in ('/api/look_photo_use', '/api/look_photo_remove'):
            own = settings_of(look); photo = next((x for x in own['photos'] if x['file'] == q.get('file')), None)
            if not photo: return self.send(200, {'ok': 0, 'message': 'This photo is no longer in the album.'})
            if p.endswith('use'): use_photo(own, photo)
            else:
                own['photos'].remove(photo)
                if own['original'] == photo['file']:
                    own['original'] = ''
                    if own['photos']: use_photo(own, own['photos'][-1])
                    else: own.update(source='', update='')
            return self.send(200, {'ok': 1})
        if p == '/api/look_photo_add':
            if q.get('as') == 'background': return self.send(200, {'ok': 1, 'file': store_photo(wide_image(1600, 900, 'Background'))})
            photo = add_photo(look, wide_image(1600, 900, 'My picture'), True); use_photo(settings_of(look), photo)
            return self.send(200, {'ok': 1, 'file': photo['file'], 'used': 1})
        if p == '/api/look_studio_save':
            own = settings_of(look)
            if q.get('s'): own['studio'] = json.loads(q['s'])
            if q.get('auto') == '1': own.update(source='auto', update='always')
            elif q.get('auto') == '0':
                if own['photos']: use_photo(own, own['photos'][-1])
                else: own.update(source='', update='')
            return self.send(200, {'ok': 1})
        if p == '/api/look_studio_clip': return self.send(200, {'id': '', 'name': ''})
        if p == '/api/look_thumb_set':
            for look_id in look.split('\n'):
                own = settings_of(look_id)
                if not own['source']: own['source'] = THUMB['default']['source']
                if 'update' in q: own['update'] = q['update']
                for x in own['photos']:
                    if x['file'] == own['original']: x.update({k: float(q[k]) for k in ('cropX', 'cropY', 'cropZoom') if k in q})
            return self.send(200, {'ok': 1})
        if p == '/api/look_thumb_camera':
            if q.get('from', '').startswith('iid:'):
                cam = next(c for c in CAMERAS if c['reference'] == q['from']); cam['id'] = cam['id'] or 'cam9'; return self.send(200, {'ok': 1, 'message': cam['id']})
            CAMERAS.insert(0, {'id': 'cam%d' % (len(CAMERAS) + 1), 'reference': 'iid:%d' % (len(CAMERAS) + 1), 'name': 'Thumbnail Camera', 'path': 'MAYO_Kaihen (2)/Thumbnail Camera %d' % len(CAMERAS), 'underAvatar': 1})
            return self.send(200, {'ok': 1, 'message': CAMERAS[0]['id']})
        if p == '/api/look_links':
            return self.send(200, {'ok': 1, 'message': '', 'links': [{'id': 'x%d' % i, 'name': n, 'avatar': 'Mayo Summer', 'scene': 'summer', 'blueprintId': 'avtr_0', 'lastUpload': '2026-11-1%d 18:00' % i, 'suggested': 0} for i, n in enumerate(['Beach', 'Yukata', 'Festival'])]})
        if p == '/api/look_link':
            for look_id in look.split('\n'):
                if q.get('from'): LINKS[look_id] = {'linkId': '', 'linkScene': '', 'sharedScenes': ['summer'], 'blueprintId': 'avtr_87654321-1234-1234-1234-1234567890ab', 'lastUpload': '2026-11-19 18:00'}
                else: LINKS[look_id] = {'linkId': '', 'linkScene': '', 'sharedScenes': [], 'blueprintId': '', 'lastUpload': ''}
            return self.send(200, {'ok': 1, 'message': '1'})
        if p == '/api/batch_state':
            def row(i, a, b):
                plan = thumb_plan(a)
                return {**{'id': a, 'name': b, 'blueprintId': '' if i % 3 == 0 else 'avtr_12345678-1234-1234-1234-1234567890ab', 'win': 1, 'and': 1 if i % 2 else 0, 'ios': 0, 'include': 1, 'members': [], 'lastUpload': '' if i % 3 == 0 else '2026-11-2%d 18:%02d' % (i % 4, i * 7 % 60)}, **CONF.get(a, {}),
                        'thumbSource': plan['source'], 'thumbUpdate': plan['update'], 'thumbInherited': plan['inherited'], 'cover': '', 'ownPicture': 0, **cover_of(a),
                        'sharedScenes': ['summer', 'halloween'] if i == 1 else [], 'linkId': 'x1' if i in (3, 6) else '', 'linkScene': 'summer' if i in (3, 6) else '', **LINKS.get(a, {})}
            return self.send(200, {'ok': 1, 'presets': [row(i, a, b) for i, (a, b) in enumerate(LOOKS)],
                'failed': [], 'defaults': {'release': 'private'}, 'batchActive': 1 if STATE['job'] and not STATE['job']['done'] else 0})
        if p == '/api/batch_upload_presets':
            STATE['job'] = {'ids': q['ids'].split('\n'), 'start': time.time(), 'done': 0}
            return self.send(200, {'ok': 1, 'job': 'j1'})
        if p == '/api/batch_job':
            j = STATE['job']
            if not j: return self.send(200, {'done': 1, 'job': ''})
            t = time.time() - j['start']; idx = int(t // 6); total = len(j['ids'])
            if idx >= total:
                # A multi-look upload fails its last look once (like a VRChat storage hiccup); the retry succeeds.
                j['done'] = 1; names = dict(LOOKS)
                failed = [j['ids'][-1]] if total > 1 and not STATE.get('uploadFailedOnce') else []
                if failed: STATE['uploadFailedOnce'] = 1
                uploaded = [i for i in j['ids'] if i not in failed]
                message = 'Uploaded %d preset%s: %s.' % (len(uploaded), '' if len(uploaded) == 1 else 's', ', '.join(names.get(i, i) for i in uploaded))
                if failed: message += '\nCould not upload:\n' + '\n'.join('%s: New-avatar upload failed: Failed to upload file' % names.get(i, i) for i in failed)
                return self.send(200, {'job': 'j1', 'done': 1, 'ok': 0 if failed else 1, 'index': total, 'total': total, 'message': message,
                                       'perLook': 1, 'uploadedIds': uploaded, 'failedIds': failed})
            return self.send(200, {'job': 'j1', 'done': 0, 'index': idx, 'total': total, 'current': j['ids'][idx], 'stage': 'Uploading', 'uploadProgress': (t % 6) / 6})
        if p == '/api/batch_cancel': STATE['job'] = None; return self.send(200, {'ok': 1, 'message': 'Cancelled'})
        if p.startswith('/api/'): return self.send(200, {'ok': 1, 'message': 'ok'})
        return self.send(404, {'ok': 0})

if LOOKS: use_photo(settings_of(LOOKS[0][0]), add_photo(LOOKS[0][0], wide_image(1600, 900, 'VRChat photo'), True, None, (.42, .5, 1.3)))
for n, (look_id, _) in enumerate(LOOKS[1:16]):
    if n % 5 == 2: continue
    shot = dict(STUDIO, pose=['hips', 'peace', 'stand', 'wave', 'paws', 'shy'][n % 6], face='clip:smile' if n % 2 else '', color=['#FFC2D6', '#BFD9FF', '#4B4C57', '#C9F2DC', '#FFE2A8', '#CDBBFF'][n % 6], color2=['#B45C86', '#4C6FA8', '#17171B', '#3E8A6B', '#D07A3F', '#5B4796'][n % 6])
    for extra in range(1 + (n == 0) * 7): use_photo(settings_of(look_id), add_photo(look_id, character(look_id, dict(shot, pose=['hips', 'peace', 'wave', 'cheer', 'paws', 'shy', 'think', 'salute'][extra] if n == 0 else shot['pose'])), False, shot))
ThreadingHTTPServer.daemon_threads = True
ThreadingHTTPServer(('127.0.0.1', args.port), H).serve_forever()
