"""Finds rights that a pod does not need, and calculates which connections network policies allow."""

VOLUMES = {"configMap", "csi", "downwardAPI", "emptyDir", "ephemeral", "persistentVolumeClaim", "projected", "secret"}


def audit(pod):
    """Sorted problems of a pod ({"spec": ...}) by the standard "restricted". An empty list is a good answer.

    For the pod: "hostNetwork", "hostPID", "hostIPC" if switched on, and "volume NAME" for kinds of volumes that are not in VOLUMES.
    For each container and init container, as "NAME: ...":
      "privileged", "allowPrivilegeEscalation" (must be false), "runAsNonRoot" (must be true, here or for the pod),
      "runAsUser 0" (here or for the pod), "capabilities" (must drop ALL and may add only NET_BIND_SERVICE),
      "seccompProfile" (RuntimeDefault or Localhost, here or for the pod), "hostPort".
    A value at the container wins over the one at the pod.
    """
    # lab:begin
    spec, common = pod["spec"], pod["spec"].get("securityContext") or {}
    problems = [name for name in ("hostNetwork", "hostPID", "hostIPC") if spec.get(name)]
    problems += [f"volume {volume['name']}" for volume in spec.get("volumes", []) if not set(volume) - {"name"} <= VOLUMES]
    for container in spec.get("containers", []) + spec.get("initContainers", []):
        own = container.get("securityContext") or {}
        both = {**common, **own}
        capabilities = own.get("capabilities") or {}
        checks = {
            "privileged": own.get("privileged"),
            "allowPrivilegeEscalation": own.get("allowPrivilegeEscalation") is not False,
            "runAsNonRoot": both.get("runAsNonRoot") is not True,
            "runAsUser 0": both.get("runAsUser") == 0,
            "capabilities": "ALL" not in capabilities.get("drop", []) or set(capabilities.get("add", [])) - {"NET_BIND_SERVICE"},
            "seccompProfile": (both.get("seccompProfile") or {}).get("type") not in ("RuntimeDefault", "Localhost"),
            "hostPort": any(port.get("hostPort") for port in container.get("ports", [])),
        }
        problems += [f"{container['name']}: {name}" for name, found in checks.items() if found]
    return sorted(problems)
    # lab:end


def fits(selector, labels):
    """An empty selector {} fits everything. Only matchLabels are used here."""
    return all(labels.get(key) == value for key, value in selector.get("matchLabels", {}).items())


def peer_fits(peer, own_namespace, pod):
    """Does one entry of from: or to: fit this pod? pod: {"namespace", "namespaceLabels", "labels"}.

    Only podSelector: pods in the namespace of the policy. Only namespaceSelector: all pods in fitting namespaces. Both in one entry: both must fit.
    """
    # lab:begin
    if "namespaceSelector" in peer:
        if not fits(peer["namespaceSelector"], pod["namespaceLabels"]):
            return False
    elif pod["namespace"] != own_namespace:
        return False
    return fits(peer.get("podSelector", {}), pod["labels"])
    # lab:end


def allowed(policies, source, target, port, protocol="TCP"):
    """May source open a connection to target? Both sides must allow it.

    A side is open if no policy selects the pod for this direction. Otherwise at least one rule must fit. A rule without from/to fits
    all pods, a rule without ports fits all ports. Every policy here names its policyTypes and its metadata.namespace.
    """
    # lab:begin One function for a direction, called twice: Egress of source, Ingress of target.
    def side(direction, own, other):
        rules, peers = ("egress", "to") if direction == "Egress" else ("ingress", "from")
        chosen = [p for p in policies if p["metadata"]["namespace"] == own["namespace"] and direction in p["spec"]["policyTypes"] and fits(p["spec"]["podSelector"], own["labels"])]
        if not chosen:
            return True
        for policy in chosen:
            for rule in policy["spec"].get(rules) or []:
                port_fits = not rule.get("ports") or any(entry["port"] == port and entry.get("protocol", "TCP") == protocol for entry in rule["ports"])
                if port_fits and (not rule.get(peers) or any(peer_fits(peer, own["namespace"], other) for peer in rule[peers])):
                    return True
        return False

    return side("Egress", source, target) and side("Ingress", target, source)
    # lab:end
