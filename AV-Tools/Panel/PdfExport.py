"""Verify SOLIDWORKS PDF pages, changing only a matched Czech footer text run."""
import re
import sys
import hashlib
from pathlib import Path
import pymupdf as pdf

FOOTER = "Produkt SOLIDWORKS pro vyučování. Jen pro účely instruktáže."
# Last standalone text operation in a native SW 2026 page. Never mask a region.
TAIL = re.compile(rb"\bBT\s+/\S+\s+1\s+Tf\s+100\s+Tz\s+[\d.]+\s+0\s+0\s+[\d.]+\s+[\d.]+\s+[\d.]+\s+Tm\s+(<[0-9A-Fa-f]+>\s*Tj)\s+ET\s*\Z")

def check(ok, msg):
    if not ok:
        raise ValueError(msg)

def text(span):
    return "".join(chr(c[0]) for c in span["chars"])

def fingerprint(page, data, spans):
    return (page.mediabox, page.cropbox, page.rotation, hashlib.sha256(data).digest(),
            [(s["font"], s["size"], s["chars"]) for s in spans])

def export(src, dst, count):
    expected = []
    removed = 0
    check(not dst.exists(), "Výstup už existuje.")
    with pdf.open(src) as doc:
        check(len(doc) == count and not doc.needs_pass, "Nesouhlasí počet listů PDF.")
        for i, page in enumerate(doc):
            data = b''.join(doc.xref_stream(x) for x in page.get_contents())
            spans = page.get_texttrace()
            hits = [j for j,s in enumerate(spans) if FOOTER in text(s)]
            if hits:
                msg = f"List {i+1} má nerozpoznanou patičku. Export zastaven."
                last = spans[-1]
                check(hits == [len(spans)-1] and text(last) == FOOTER and
                      last["bbox"][1] > .93 * page.rect.height and
                      last["bbox"][0] < .15 * page.rect.width, msg)
                m = TAIL.search(data)
                check(m is not None, msg)
                a,b = m.span(1)
                # Same byte count, even when SW splits a text object across streams.
                offset = 0
                for ref in page.get_contents():
                    chunk = doc.xref_stream(ref)
                    end = offset + len(chunk)
                    if a < end and b > offset:
                        lo,hi = max(a-offset,0),min(b-offset,len(chunk))
                        doc.update_stream(ref,chunk[:lo]+b" "*(hi-lo)+chunk[hi:])
                    offset = end
                data = data[:a]+b" "*(b-a)+data[b:]
                spans = spans[:-1]
                removed += 1
            expected.append(fingerprint(page,data,spans))
        check(removed in (0,count), "Nápis nebyl rozpoznán na všech listech.")
        doc.save(dst, garbage=1)
    with pdf.open(dst) as doc:
        check(len(doc)==count, "Chybí list PDF.")
        for i,page in enumerate(doc):
            check(fingerprint(page,b''.join(doc.xref_stream(x) for x in page.get_contents()),page.get_texttrace())==expected[i]
                  and FOOTER not in page.get_text(), f"Kontrola obsahu listu {i+1} selhala.")
    print(removed)

if __name__=="__main__":
    try:
        export(Path(sys.argv[1]), Path(sys.argv[2]), int(sys.argv[3]))
    except Exception as exc:
        print(str(exc),file=sys.stderr)
        sys.exit(1)

