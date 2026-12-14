#!/usr/bin/env python3
"""Convert a single-mesh .glb (e.g. from TRELLIS / Tripo) into Unity-friendly OBJ + texture.
Usage: glb_to_obj.py in.glb out_folder name
Writes out_folder/name.obj and out_folder/name_basecolor.(png|jpg). Unity imports OBJ without extra packages."""
import json, struct, sys, os

def read_glb(path):
    d = open(path, 'rb').read()
    assert d[:4] == b'glTF', 'not a glb'
    off, js, bn = 12, None, b''
    while off < len(d):
        ln, ty = struct.unpack('<II', d[off:off+8]); chunk = d[off+8:off+8+ln]; off += 8 + ln
        if ty == 0x4E4F534A: js = json.loads(chunk)
        elif ty == 0x004E4942: bn = chunk
    return js, bn

def accessor(js, bn, idx):
    a = js['accessors'][idx]; bv = js['bufferViews'][a['bufferView']]
    n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
    fmt = {5126: 'f', 5125: 'I', 5123: 'H', 5121: 'B'}[a['componentType']]
    size = struct.calcsize(fmt) * n
    stride = bv.get('byteStride', size)
    base = bv.get('byteOffset', 0) + a.get('byteOffset', 0)
    out = []
    for i in range(a['count']):
        out.append(struct.unpack_from('<' + fmt * n, bn, base + i * stride))
    return out

def main(src, out_dir, name):
    js, bn = read_glb(src)
    os.makedirs(out_dir, exist_ok=True)
    prim = js['meshes'][0]['primitives'][0]
    pos = accessor(js, bn, prim['attributes']['POSITION'])
    nor = accessor(js, bn, prim['attributes']['NORMAL']) if 'NORMAL' in prim['attributes'] else None
    uv = accessor(js, bn, prim['attributes']['TEXCOORD_0']) if 'TEXCOORD_0' in prim['attributes'] else None
    idx = [i[0] for i in accessor(js, bn, prim['indices'])]
    with open(os.path.join(out_dir, name + '.obj'), 'w') as f:
        f.write('# converted from glb by Tools/statues/glb_to_obj.py\no %s\n' % name)
        for p in pos: f.write('v %.6f %.6f %.6f\n' % p)
        if uv:
            for t in uv: f.write('vt %.6f %.6f\n' % (t[0], 1.0 - t[1]))   # glTF v is top-down, OBJ is bottom-up
        if nor:
            for n in nor: f.write('vn %.6f %.6f %.6f\n' % n)
        for i in range(0, len(idx), 3):
            tri = [idx[i], idx[i+1], idx[i+2]]
            def v(k):
                k += 1
                if uv and nor: return '%d/%d/%d' % (k, k, k)
                if uv: return '%d/%d' % (k, k)
                if nor: return '%d//%d' % (k, k)
                return str(k)
            f.write('f %s %s %s\n' % (v(tri[0]), v(tri[1]), v(tri[2])))
    # base colour texture
    tex = None
    mat = (js.get('materials') or [{}])[0]
    ti = mat.get('pbrMetallicRoughness', {}).get('baseColorTexture', {}).get('index')
    if ti is not None:
        img = js['images'][js['textures'][ti]['source']]; bv = js['bufferViews'][img['bufferView']]
        data = bn[bv.get('byteOffset', 0): bv.get('byteOffset', 0) + bv['byteLength']]
        ext = 'png' if img.get('mimeType', '').endswith('png') else 'jpg'
        tex = '%s_basecolor.%s' % (name, ext)
        open(os.path.join(out_dir, tex), 'wb').write(data)
    xs = [p[0] for p in pos]; ys = [p[1] for p in pos]; zs = [p[2] for p in pos]
    print('wrote', name, 'verts', len(pos), 'tris', len(idx)//3, 'texture', tex)
    print('size (m) x=%.2f y=%.2f z=%.2f' % (max(xs)-min(xs), max(ys)-min(ys), max(zs)-min(zs)))

if __name__ == '__main__':
    main(*sys.argv[1:4])
