"""Browser-origin policy for the desktop API and for hosted deployments."""
from __future__ import annotations

import ipaddress
import os
from urllib.parse import urlparse, urlsplit

LOOPBACK_HOSTS = {"127.0.0.1", "localhost", "::1"}
_TRUTHY = {"1", "true", "yes", "on"}


def _normalize_origin(origin: str) -> str | None:
    """Return a bare scheme://host[:port] origin, or None when malformed."""
    try:
        parsed = urlparse(str(origin).strip())
        port = parsed.port
    except ValueError:
        return None
    if parsed.scheme not in {"http", "https"} or not parsed.hostname:
        return None
    if parsed.username or parsed.password:
        return None
    if parsed.path not in {"", "/"} or parsed.query or parsed.fragment:
        return None
    host = parsed.hostname.lower()
    if ":" in host:
        host = f"[{host}]"
    return f"{parsed.scheme}://{host}:{port}" if port else f"{parsed.scheme}://{host}"


def _authority(value: str, default_scheme: str = "") -> tuple[str, int] | None:
    """Parse an origin or Host authority without manual IPv6 splitting."""
    text = str(value or "").strip()
    try:
        parsed = urlsplit(text if "://" in text else f"//{text}")
        port = parsed.port
    except ValueError:
        return None
    if not parsed.hostname:
        return None
    scheme = (parsed.scheme or default_scheme).lower()
    default_port = 443 if scheme == "https" else 80 if scheme == "http" else None
    return parsed.hostname.lower().rstrip("."), port if port is not None else default_port


def public_origins() -> set[str]:
    """Extra origins trusted in a hosted deployment.

    The desktop app leaves ``BOOKVOICE_PUBLIC_ORIGIN`` unset and keeps its
    loopback-only policy. A hosted deployment sets it to the exact origin the
    browser will use, e.g. ``https://bookvoice--app.modal.run``.
    """
    raw = os.environ.get("BOOKVOICE_PUBLIC_ORIGIN", "")
    allowed = set()
    for candidate in str(raw).replace(",", " ").split():
        normalized = _normalize_origin(candidate)
        if normalized:
            allowed.add(normalized)
    return allowed


def allow_private_origins() -> bool:
    """Whether explicitly enabled LAN mode may match the request's own origin."""
    return str(os.environ.get("BOOKVOICE_ALLOW_PRIVATE_ORIGINS", "")).strip().lower() in _TRUTHY


def _is_private_host(hostname: str) -> bool:
    try:
        return ipaddress.ip_address(hostname).is_private or ipaddress.ip_address(hostname).is_link_local
    except ValueError:
        return False


def _origin_matches_request(
    normalized_origin: str,
    *,
    request_scheme: str,
    request_host: str,
    forwarded_proto: str,
    trust_proxy_headers: bool,
) -> bool:
    expected_scheme = request_scheme.lower()
    if trust_proxy_headers:
        forwarded = str(forwarded_proto or "").split(",", 1)[0].strip().lower()
        if forwarded in {"http", "https"}:
            expected_scheme = forwarded
    origin = _authority(normalized_origin, expected_scheme)
    host = _authority(request_host, expected_scheme)
    if origin is None or host is None:
        return False
    return origin == host


def _request_host_is_loopbackish(host_header: str) -> bool:
    """Whether Host names this machine's own loopback or permitted LAN interface."""
    authority = _authority(host_header, "http")
    if authority is None:
        return False
    candidate = authority[0]
    if candidate in LOOPBACK_HOSTS:
        return True
    return allow_private_origins() and _is_private_host(candidate)


def _matches_request_origin(
    normalized_origin: str,
    *,
    request_scheme: str = "",
    request_host: str = "",
    forwarded_proto: str = "",
    trust_proxy_headers: bool = False,
) -> bool:
    """Return whether Origin exactly matches the request's own origin."""
    if not _request_host_is_loopbackish(request_host):
        return False
    return _origin_matches_request(
        normalized_origin,
        request_scheme=request_scheme,
        request_host=request_host,
        forwarded_proto=forwarded_proto,
        trust_proxy_headers=trust_proxy_headers,
    )


def is_allowed_browser_origin(
    origin: str | None,
    *,
    request_scheme: str = "",
    request_host: str = "",
    forwarded_proto: str = "",
    trust_proxy_headers: bool = False,
) -> bool:
    """Allow native requests, exact same-origin browsers, and configured origins."""
    if origin is None or not origin.strip():
        return True
    normalized = _normalize_origin(origin)
    if normalized is None:
        return False
    if _matches_request_origin(
        normalized,
        request_scheme=request_scheme,
        request_host=request_host,
        forwarded_proto=forwarded_proto,
        trust_proxy_headers=trust_proxy_headers,
    ):
        return True
    return normalized in public_origins()
