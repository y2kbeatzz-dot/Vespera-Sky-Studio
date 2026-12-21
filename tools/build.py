#!/usr/bin/env python3
"""Build versioned VPM and manual Unity archives, update listing checksum."""
import gzip, hashlib, io, json, re, tarfile, zipfile
from pathlib import Path
base=Path(__file__).resolve().parents[1]
root=base/'Packages/dev.ksyusha.vespera'
manifest=json.loads((root/'package.json').read_text())
name,version=manifest['name'],manifest['version']
dist=base/'dist'
dist.mkdir(exist_ok=True)
zip_path=dist/f'{name}-{version}.zip'
with zipfile.ZipFile(zip_path,'w',zipfile.ZIP_DEFLATED) as z:
    for p in sorted(root.rglob('*')):
        if p.is_file():
            entry=zipfile.ZipInfo(p.relative_to(root).as_posix(),(2026,1,1,0,0,0))
            entry.compress_type=zipfile.ZIP_DEFLATED
            z.writestr(entry,p.read_bytes())
with zipfile.ZipFile(zip_path) as z:
    assert z.testzip() is None
    assert json.loads(z.read('package.json'))==manifest
listing_path=base/'index.json'
listing=json.loads(listing_path.read_text())
listing['packages'].setdefault(name,{'versions':{}})['versions'][version]={**manifest,'zipSHA256':hashlib.sha256(zip_path.read_bytes()).hexdigest()}
listing_path.write_text(json.dumps(listing,ensure_ascii=False,indent=2)+'\n')
unity_path=dist/f'Vespera-Sky-Studio-{version}.unitypackage'
with unity_path.open('wb') as stream,gzip.GzipFile(fileobj=stream,filename='',mtime=0) as gz,tarfile.open(fileobj=gz,mode='w',format=tarfile.USTAR_FORMAT) as t:
    for meta in sorted(root.rglob('*.meta')):
        rel=meta.relative_to(root).as_posix()[:-5]
        asset=root/rel
        guid=re.search(r'^guid: (\w+)$',meta.read_text(),re.M)[1]
        for key,data in [('asset.meta',meta.read_bytes()),('pathname',('Assets/Vespera/'+rel).encode()),('asset',asset.read_bytes() if asset.is_file() else None)]:
            if data is None: continue
            info=tarfile.TarInfo(guid+'/'+key)
            info.size=len(data)
            t.addfile(info,io.BytesIO(data))
with tarfile.open(unity_path) as t:
    for member in t.getmembers():
        if member.name.endswith('/pathname'):
            rel=t.extractfile(member).read().decode().removeprefix('Assets/Vespera/')
            assert (root/rel).exists()
            if (root/rel).is_file():
                assert t.extractfile(member.name.removesuffix('/pathname')+'/asset').read()==(root/rel).read_bytes()
print(zip_path.name,listing['packages'][name]['versions'][version]['zipSHA256'])
print(unity_path.name)
