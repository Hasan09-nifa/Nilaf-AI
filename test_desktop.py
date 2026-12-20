from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).parent))
import agent as a
req="Open https://www.microsoft.com, inspect the visible menu items, and scroll down twice."
plan=a.plan(req)
assert [s["action"] for s in plan]==["browse","inspect","scroll"]
assert plan[-1]["amount"]==-6
opened=[];actions=[]
a.default_browser=lambda:"edge"
a.os.startfile=lambda url:opened.append(url)
a.ui_action=lambda s:actions.append(dict(s)) or "Example visible controls"
ctx=a.execute(plan,req)
assert opened==["https://www.microsoft.com"]
assert ctx["browser"]=="edge" and all(s["app"]=="edge" for s in actions)
# A model's mistaken Chrome assumption is corrected after the default browser is launched.
actions.clear()
a.execute([a.step("browse",url="https://www.microsoft.com"),a.step("inspect",app="chrome"),a.step("scroll",app="chrome",amount=-2)],req)
assert all(s["app"]=="edge" for s in actions)
req2="Open Windows Settings, navigate to Personalization, select Background, and change my desktop wallpaper to a built-in Windows wallpaper."
assert [x["action"] for x in a.plan(req2)]==["settings_page","wallpaper_builtin"]
assert a.plan("Open Windows Settings to Sound")[0]["page"]=="sound"
assert a.plan("Open Microsoft Edge and search Bing for FortiGate 70G and show results")[0]["query"]=="FortiGate 70G"
a.wallpaper_managed=lambda:True
try:a.change_builtin_wallpaper()
except RuntimeError as e:assert "managed" in str(e)
else:raise AssertionError("Managed wallpaper not blocked")
assert a.builtin_wallpapers(Path(r"C:\Windows\Web\Wallpaper"))
print("BROWSER ROUTING, SEARCH, SETTINGS, WALLPAPER POLICY TESTS PASSED")
