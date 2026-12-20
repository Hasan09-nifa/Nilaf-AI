from pathlib import Path
import tempfile, urllib.parse
import agent as a
def no_model(*args,**kwargs):raise AssertionError("Direct route must not use model")
a.local_json=no_model
goal="Open Microsoft Edge, go to Amazon.in, search for a dual monitor arm for two 27-inch monitors, inspect the results, and compare three products based on price and ratings."
plan=a.plan(goal)
assert [x["action"] for x in plan]==["amazon_search","amazon_compare"]
assert all(x["app"]=="edge" for x in plan)
url=a.amazon_search_url(plan[0]["host"],plan[0]["query"],goal)
assert urllib.parse.urlsplit(url).hostname=="www.amazon.in"
assert urllib.parse.parse_qs(urllib.parse.urlsplit(url).query)["k"]==["a dual monitor arm for two 27-inch monitors"]
assert a.authorized_web_url("https://www.amazon.in/",goal)=="https://www.amazon.in/"
for url in ["https://amazon.in.example.com","https://amazon.in@evil.com","file:///C:/test","https://amazon.in/unrequested"]:
    try:a.authorized_web_url(url,goal)
    except RuntimeError:pass
    else:raise AssertionError("Unrequested URL accepted: "+url)
opened=[]
a.app_path=lambda app:app+".exe"
a.subprocess.Popen=lambda args:opened.append(args)
a.matching_browser_document=lambda *args:["Sample dual monitor arm A","₹2,750","4.2 out of 5 stars","Sample dual monitor arm B","₹3,199","4.5 out of 5 stars","Sample dual monitor arm C","₹2,999","4.1 out of 5 stars"]
a.local_json=lambda *args,**kwargs:{"products":[{"title":0,"price":1,"rating":2},{"title":3,"price":4,"rating":5},{"title":6,"price":7,"rating":8}]}
a.execute(plan,goal)
assert opened==[["edge.exe",a.amazon_search_url(plan[0]["host"],plan[0]["query"],goal)]]
a.local_json=lambda *args,**kwargs:{"products":[{"title":0,"price":20,"rating":2}]}
assert not a.amazon_comparison(["Sample dual monitor arm A","₹2,750","4.2 out of 5 stars"],"monitor arm")
a.local_json=no_model
goal2="Open the Windows temporary files folder, inspect its contents, and show me how much storage it occupies without deleting anything."
assert [x["action"] for x in a.plan(goal2)]==["open_folder","folder_size"]
assert a.folder_path("%TEMP%").is_dir()
goal3="Open my Downloads folder, find the five most recently downloaded PDF files, and display their names."
assert [x["action"] for x in a.plan(goal3)]==["open_folder","recent_pdfs"]
with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as tmp:
    d=Path(tmp)
    (d/"nested").mkdir()
    (d/"A.pdf").write_bytes(b"123")
    (d/"nested"/"B.pdf").write_bytes(b"12345")
    assert a.folder_size_report(d)==8
    assert len(a.recent_pdf_report(d))==1
    assert (d/"A.pdf").read_bytes()==b"123"
    assert (d/"nested"/"B.pdf").read_bytes()==b"12345"
print("EXACT AMAZON, TEMP FOLDER AND RECENT PDF REQUESTS PASSED; NO MODEL PLAN; MOCK BROWSER; REAL SYNTHETIC FOLDER")

# Voice transcriptions take the same direct route as typed commands.
from types import SimpleNamespace
for command in ("Hi Nilaf close file manager","Close File Explorer","Close the File Manager"):
    assert a.plan(command)==[{"action":"close_file_manager"}]
assert a.plan("Open File Manager")==[{"action":"open_app","app":"file explorer"}]
closed=[]
def enum_windows(cb,param):
    for hwnd in (1,2,3,4):cb(hwnd,param)
a.win32gui=SimpleNamespace(EnumWindows=enum_windows,IsWindowVisible=lambda h:True,GetClassName=lambda h:{1:"Shell_TrayWnd",2:"CabinetWClass",3:"CabinetWClass",4:"Notepad"}[h],PostMessage=lambda h,*x:closed.append(h),IsWindow=lambda h:h not in closed)
a.win32process=SimpleNamespace(GetWindowThreadProcessId=lambda hwnd:(0,hwnd))
a.psutil=SimpleNamespace(Process=lambda pid:SimpleNamespace(name=lambda:"explorer.exe" if pid in (1,2,3) else "notepad.exe"))
a.execute(a.plan("Close File Manager"),"Close File Manager")
assert closed==[2],closed
print("FILE MANAGER CLOSE ROUTE PASSED; MOCK EXPLORER WINDOWS; SHELL NOT CLOSED")
