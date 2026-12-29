"""Generate a deterministic 10,000-row Excel workbook for DietCok SSIS scale testing.

Produces the exact same Foods worksheet and SHA-256 hash on every run using only
the Python standard library. Do not commit the generated .xlsx file.

Expected breakdown against a freshly seeded DietCok database (12 default foods):
- Total source rows : 10,000 (SourceRow 1..10000)
- Unique valid rows :  8,500 (inserted on Run 1; skipped as duplicates on Runs 2..N)
- Duplicate rows    :    500 (490 in-file duplicates with casing/whitespace + 10 seeded foods)
- Rejected rows     :  1,000 (200 MISSING_NAME, 200 MISSING_CALORIES, 200 INVALID_CALORIES,
                              150 INVALID_PROTEIN, 150 INVALID_CARBS, 100 INVALID_FAT)
"""

from __future__ import annotations

import hashlib
import sys
import zipfile
from pathlib import Path
from xml.sax.saxutils import escape

ZIP_DATE = (2026, 1, 1, 0, 0, 0)

SEEDED_FOOD_NAMES = [
    "Muz (100g)",
    "Elma (100g)",
    "Tavuk Göğsü (100g)",
    "Beyaz Pirinç Pilavı (100g)",
    "Haşlanmış Yumurta (Adet - 50g)",
    "Yulaf Ezmesi (100g)",
    "Tam Yağlı Süt (100ml)",
    "Tam Buğday Ekmeği (Dilim - 30g)",
    "Zeytinyağı (Yemek Kaşığı - 10ml)",
    "Dana Biftek (100g)",
]

CONTENT_TYPES_XML = (
    '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
    '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">'
    '<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>'
    '<Default Extension="xml" ContentType="application/xml"/>'
    '<Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>'
    '<Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>'
    '<Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>'
    '<Override PartName="/xl/sharedStrings.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml"/>'
    '</Types>'
)

RELS_XML = (
    '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
    '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
    '<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>'
    '</Relationships>'
)

WORKBOOK_RELS_XML = (
    '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
    '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
    '<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>'
    '<Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>'
    '<Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/sharedStrings" Target="sharedStrings.xml"/>'
    '</Relationships>'
)

WORKBOOK_XML = (
    '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
    '<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" '
    'xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">'
    '<sheets><sheet name="Foods" sheetId="1" r:id="rId1"/></sheets>'
    '</workbook>'
)

STYLES_XML = (
    '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
    '<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">'
    '<numFmts count="1"><numFmt numFmtId="164" formatCode="@"/></numFmts>'
    '<fonts count="2">'
    '<font><sz val="11"/><name val="Calibri"/></font>'
    '<font><b/><sz val="11"/><name val="Calibri"/></font>'
    '</fonts>'
    '<fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills>'
    '<borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>'
    '<cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>'
    '<cellXfs count="3">'
    '<xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>'
    '<xf numFmtId="164" fontId="1" fillId="0" borderId="0" xfId="0" applyFont="1" applyNumberFormat="1"/>'
    '<xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>'
    '</cellXfs>'
    '</styleSheet>'
)


def build_rows() -> list[tuple[str, str, str, str, str, str]]:
    rows: list[tuple[str, str, str, str, str, str]] = []
    source_row = 1

    # 1..8500: Unique valid new foods (mix of decimal dots, decimal commas, whitespace, and empty optional macros)
    for i in range(1, 8501):
        name = f"Scale Food {i:05d} (100g)" if i % 10 != 0 else f"  Scale Food {i:05d} (100g)  "
        calories = str(50 + (i * 7) % 550)
        p_val = f"{((i % 35) + 0.5):.1f}"
        c_val = f"{((i % 60) + 0.2):.1f}"
        f_val = f"{((i % 25) + 0.3):.1f}"
        if i % 2 == 0:
            p_val = p_val.replace(".", ",")
            c_val = c_val.replace(".", ",")
            f_val = f_val.replace(".", ",")
        if i % 25 == 0:
            p_val = ""
        rows.append((str(source_row), name, calories, p_val, c_val, f_val))
        source_row += 1

    # 8501..8990: 490 in-file duplicates (different casing & leading/trailing whitespace)
    for i in range(1, 491):
        rows.append((str(source_row), f"  scale food {i:05d} (100g)  ", "199", "9,9", "19,9", "4,9"))
        source_row += 1

    # 8991..9000: 10 duplicates already present in seeded dbo.Foods
    for seeded_name in SEEDED_FOOD_NAMES:
        rows.append((str(source_row), f" {seeded_name.lower()} ", "100", "1.0", "2.0", "0.5"))
        source_row += 1

    # 9001..9200: 200 MISSING_NAME
    for i in range(200):
        rows.append((str(source_row), "   " if i % 2 == 0 else "", "120", "5.0", "10.0", "2.0"))
        source_row += 1

    # 9201..9400: 200 MISSING_CALORIES
    for i in range(200):
        rows.append((str(source_row), f"Missing Kcal {i + 1}", "", "5.0", "10.0", "2.0"))
        source_row += 1

    # 9401..9600: 200 INVALID_CALORIES
    for i in range(200):
        bad_cal = "-15" if i % 2 == 0 else "abc"
        rows.append((str(source_row), f"Invalid Kcal {i + 1}", bad_cal, "5.0", "10.0", "2.0"))
        source_row += 1

    # 9601..9750: 150 INVALID_PROTEIN
    for i in range(150):
        bad_p = "-1.5" if i % 2 == 0 else "not_num"
        rows.append((str(source_row), f"Invalid Protein {i + 1}", "110", bad_p, "10.0", "2.0"))
        source_row += 1

    # 9751..9900: 150 INVALID_CARBS
    for i in range(150):
        bad_c = "-2,5" if i % 2 == 0 else "bad_c"
        rows.append((str(source_row), f"Invalid Carbs {i + 1}", "110", "5.0", bad_c, "2.0"))
        source_row += 1

    # 9901..10000: 100 INVALID_FAT
    for i in range(100):
        bad_f = "-0.5" if i % 2 == 0 else "bad_f"
        rows.append((str(source_row), f"Invalid Fat {i + 1}", "110", "5.0", "10.0", bad_f))
        source_row += 1

    assert len(rows) == 10000, f"Expected 10000 rows, got {len(rows)}"
    return rows


def write_xlsx(output_path: Path) -> str:
    headers = ("SourceRow", "Name", "Calories", "Protein", "Carbs", "Fat")
    all_rows = [headers] + build_rows()

    shared_index: dict[str, int] = {}
    shared_list: list[str] = []

    def intern(value: str) -> int:
        idx = shared_index.get(value)
        if idx is None:
            idx = len(shared_list)
            shared_index[value] = idx
            shared_list.append(value)
        return idx

    cols = ("A", "B", "C", "D", "E", "F")
    sheet_parts = [
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>',
        '<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">',
        f'<dimension ref="A1:F{len(all_rows)}"/>',
        '<sheetData>',
    ]

    for row_num, row_values in enumerate(all_rows, start=1):
        style = "1" if row_num == 1 else "2"
        cells = []
        for col_letter, val in zip(cols, row_values):
            if val == "":
                continue
            s_idx = intern(val)
            cells.append(f'<c r="{col_letter}{row_num}" s="{style}" t="s"><v>{s_idx}</v></c>')
        sheet_parts.append(f'<row r="{row_num}" spans="1:6">{"".join(cells)}</row>')

    sheet_parts.append("</sheetData></worksheet>")
    sheet_xml = "".join(sheet_parts).encode("utf-8")

    ss_parts = [
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>',
        f'<sst xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" count="{len(shared_list)}" uniqueCount="{len(shared_list)}">',
    ]
    for s in shared_list:
        preserve = ' xml:space="preserve"' if (s != s.strip()) else ""
        ss_parts.append(f"<si><t{preserve}>{escape(s)}</t></si>")
    ss_parts.append("</sst>")
    shared_strings_xml = "".join(ss_parts).encode("utf-8")

    output_path.parent.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(output_path, "w", compression=zipfile.ZIP_DEFLATED) as zf:
        entries = [
            ("[Content_Types].xml", CONTENT_TYPES_XML.encode("utf-8")),
            ("_rels/.rels", RELS_XML.encode("utf-8")),
            ("xl/_rels/workbook.xml.rels", WORKBOOK_RELS_XML.encode("utf-8")),
            ("xl/workbook.xml", WORKBOOK_XML.encode("utf-8")),
            ("xl/styles.xml", STYLES_XML.encode("utf-8")),
            ("xl/sharedStrings.xml", shared_strings_xml),
            ("xl/worksheets/sheet1.xml", sheet_xml),
        ]
        for name, data in entries:
            info = zipfile.ZipInfo(name, date_time=ZIP_DATE)
            info.compress_type = zipfile.ZIP_DEFLATED
            zf.writestr(info, data)

    digest = hashlib.sha256(output_path.read_bytes()).hexdigest().upper()
    return digest


def main() -> int:
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("Foods_10k.xlsx")
    digest = write_xlsx(out)
    print(f"Generated {out} (rows=10000, valid=8500, duplicates=500, rejected=1000, sha256={digest})")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
