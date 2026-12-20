import sys, tempfile, pathlib, zipfile, xml.etree.ElementTree as ET, subprocess, base64, json, time
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parent))
import agent as a
assert a.arithmetic("1250*8+3500")=="13500"
assert a.arithmetic("1250 multiplied by 3, add 250, and display the final result")=="4000"
assert a.arithmetic("25+75")=="100"
for x in ["2**100","__import__('os')","1/0"]:
    try:a.arithmetic(x)
    except Exception:pass
    else:raise AssertionError(x)
assert a.direct_plan('Open Calculator and calculate 1250*8+3500. Read the final result. Then open Notepad and prepare a professional expense report containing the calculation, total amount in KWD, today\'s date and the heading Monthly IT Expense Report.')[1]["action"]=="notepad"
assert [x["action"] for x in a.direct_plan("Find the latest quotation PDF in Downloads, extract the prices and total, and open Word to prepare a summary.")]==["find","read_pdf","summarize","word"]
assert a.direct_plan('Open Notepad and type "Hello"')[0]["text"]=="Hello"
assert a.direct_plan("Open Downloads")[0]["action"]=="open_folder"
for obj in [{"steps":[{"action":"open_app"}]},{"steps":[{"action":"shell","cmd":"whoami"}]},{"steps":[{"action":"open_app","app":"cmd"}]}]:
    try:a.validate_plan(obj)
    except ValueError:pass
    else:raise AssertionError(obj)
with tempfile.TemporaryDirectory(dir=pathlib.Path(__file__).parent) as folder:
    a.DIRS["downloads"]=pathlib.Path(folder)
    doc=a.make_word("Test report","Supplier: Old Test Supplier\nTotal: 110.000 KWD")
    original=doc.read_bytes()
    new=a.replace_word(doc,"Old Test Supplier","New Test Supplier")
    assert doc.read_bytes()==original
    with zipfile.ZipFile(new) as z: assert b"New Test Supplier" in z.read("word/document.xml")
    book=a.make_excel("Toner prices",[["Description","KWD"],["Black",26],["Yellow",28],["Magenta",28],["Cyan",28],["Total",110]])
    with zipfile.ZipFile(book) as z: assert b"<v>110</v>" in z.read("xl/worksheets/sheet1.xml")
    # Search and OCR a known PDF. All files are synthetic.
    fixture=pathlib.Path(__file__).resolve().parent/"Sample.pdf"
    (pathlib.Path(folder)/"Quotation 119.pdf").write_bytes(fixture.read_bytes())
    assert a.find_files("quotation pdf","downloads",True).name=="Quotation 119.pdf"
    result=a.read_pdf(fixture)
    print("OCR:",result)
    assert all(x in result for x in ["119","26.000","28.000","110.000"])
    ctx=a.main("Open Calculator and calculate 1250*8+3500. Read the final result. Then open Notepad and prepare a professional expense report containing the calculation, total amount in KWD, today's date and the heading Monthly IT Expense Report.",dry=True)
    assert ctx["result"]=="13500"
    # A valid structured plan can execute a dependent file-writing workflow without a second planner call.
    ctx=a.execute([a.step("calculate",expression="26+28+28+28"),a.step("word",title="Verified toner report",text="Total: {{result}} KWD")],"fixture",True)
    assert ctx["result"]=="110"
print("ALL TESTS PASSED")
