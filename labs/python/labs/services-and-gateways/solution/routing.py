"""Calculates where a request ends up. Works on manifests as dictionaries."""


def fits(selector, labels):
    """True if every label of a selector that is not empty is there."""
    # lab:begin
    return bool(selector) and all(labels.get(key) == value for key, value in selector.items())
    # lab:end


def endpoints(service, pods, port):
    """Sorted addresses such as "10.244.0.5:8000" for one port of a Service.

    pods: [{"ip", "labels", "ready", "ports": {name: number}}]. targetPort may be a number, a name, or missing (then it equals port).
    A pod that does not have the name is left out. Raise ValueError if the Service does not have this port.
    """
    # lab:begin
    found = [entry for entry in service["spec"]["ports"] if entry["port"] == port]
    if not found:
        raise ValueError(f"{service['metadata']['name']} has no port {port}")
    target = found[0].get("targetPort", port)
    result = []
    for pod in pods:
        if pod["ready"] and fits(service["spec"].get("selector"), pod["labels"]):
            number = pod["ports"].get(target) if isinstance(target, str) else target
            if number:
                result.append(f"{pod['ip']}:{number}")
    return sorted(result)
    # lab:end


def path_fits(match, path):
    """PathPrefix /tea fits /tea and /tea/green, but not /teapot. Exact fits only the same path. Without a path everything fits."""
    # lab:begin
    wanted = match.get("path", {"type": "PathPrefix", "value": "/"})
    if wanted.get("type", "PathPrefix") == "Exact":
        return path == wanted["value"]
    prefix = wanted["value"].rstrip("/")
    return path == prefix or path.startswith(prefix + "/")
    # lab:end


def choose(route, host, path, headers=None):
    """The backendRefs of the best rule, or None if nothing fits.

    A hostname *.example.org fits tea.example.org and a.b.example.org, but not example.org. Exact paths win, then the longest
    path, then the larger number of headers, then the earlier rule. Names of headers ignore capital letters.
    """
    # lab:begin
    headers = {name.lower(): value for name, value in (headers or {}).items()}
    names = route["spec"].get("hostnames", [])
    if names and not any(host == name or name.startswith("*.") and host.endswith(name[1:]) for name in names):
        return None
    best, chosen = None, None
    for rule in route["spec"]["rules"]:
        for match in rule.get("matches") or [{}]:
            needed = match.get("headers", [])
            if not path_fits(match, path) or any(headers.get(h["name"].lower()) != h["value"] for h in needed):
                continue
            place = match.get("path", {"value": "/"})
            rank = (place.get("type") == "Exact", len(place["value"]), len(needed))
            if best is None or rank > best:
                best, chosen = rank, rule["backendRefs"]
    return chosen
    # lab:end


def split(backends, number):
    """The name of the backend for request number 0 to 99, if each one gets its share in order. A missing weight is 1, weight 0 gets nothing."""
    # lab:begin Compare number * total with the growing sum of the weights * 100.
    weights = [(backend["name"], backend.get("weight", 1)) for backend in backends]
    total, reached = sum(weight for _, weight in weights), 0
    for name, weight in weights:
        reached += weight
        if number * total < reached * 100:
            return name
    raise ValueError("no backend gets visitors")
    # lab:end
