from pathlib import Path
import sys,tempfile,zipfile
sys.path.insert(0,str(Path(__file__).parent))
import agent as a
request="Create an Excel spreadsheet for IT expenses with Black toner 26 KWD, Yellow toner 28 KWD, Magenta toner 28 KWD and Cyan toner 28 KWD. Include the total of 110 KWD."
# Force any unexpected model call to fail the test.
def no_model(*args,**kwargs):
    raise AssertionError("Unexpected model call")
a.local_json=no_model
steps=a.plan(request)
assert len(steps)==1 and steps[0]["action"]=="excel"
assert steps[0]["rows"]==[["Description","KWD"],["Black toner",26],["Yellow toner",28],["Magenta toner",28],["Cyan toner",28],["Total",110]]
try:a.plan(request.replace("110 KWD","999 KWD"))
except ValueError:pass
else:raise AssertionError("Incorrect total accepted")
with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as t:
    a.DIRS["downloads"]=Path(t)
    opened=[]
    a.os.startfile=lambda path:opened.append(Path(path))
    ctx=a.execute(steps,request)
    assert ctx["file"]==opened[0]
    with zipfile.ZipFile(ctx["file"]) as z:
        assert b"<v>110</v>" in z.read("xl/worksheets/sheet1.xml")
        assert all(x.encode() in z.read("xl/worksheets/sheet1.xml") for x in ["Black toner","Yellow toner","Magenta toner","Cyan toner"])
# Exercise planning fallback with a simulated Ollama reply, verifying a constrained schema reaches the client.
def fake_model(prompt,**kwargs):
    assert kwargs["schema"]["properties"]["steps"]["items"]["properties"]["action"]["enum"]==["word"]
    return {"steps":[{"action":"word","title":"Maintenance","text":"Sample content"}]}
a.local_json=fake_model
assert a.plan("Create a Word report about routine maintenance")[0]["action"]=="word"
print("EXACT SCREENSHOT REQUEST PASSED; OFFICE SCHEMA TEST PASSED")
