from pathlib import Path
import re


ROOT = Path(__file__).resolve().parents[1]
XAML = ROOT / "desktop" / "BookVoice.App" / "MainWindow.xaml"
TOKENS = ROOT / "frontend" / "src" / "styles" / "tokens.css"


def test_webview_default_background_matches_frontend_night_token():
    xaml = XAML.read_text(encoding="utf-8")
    tokens = TOKENS.read_text(encoding="utf-8")
    match = re.search(r'DefaultBackgroundColor="(#[0-9A-Fa-f]{6,8})"', xaml)
    assert match, "WebView2 DefaultBackgroundColor is missing"
    night = re.search(
        r':root\[data-palette="paper"\]\[data-mode="dark"\][^{]*\{[^}]*--bg:\s*(#[0-9A-Fa-f]{6,8})',
        tokens,
        re.DOTALL,
    )
    assert night, "frontend Night --bg token is missing"
    assert match.group(1).lower() == night.group(1).lower()
