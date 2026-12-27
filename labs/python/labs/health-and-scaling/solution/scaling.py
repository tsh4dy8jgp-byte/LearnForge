"""Calculations of the autoscaler, the scheduler and the kubelet."""

import math


def desired(current, value, target, least=1, most=10):
    """Number of pods that the HPA wants. Nothing changes within 10 percent of the target. The result stays from least to most."""
    # lab:begin
    ratio = value / target
    wanted = current if abs(ratio - 1) <= 0.1 else math.ceil(current * ratio)
    return min(max(wanted, least), most)
    # lab:end


def qos(resources):
    """The class of a container from {"requests": {...}, "limits": {...}}.

    Guaranteed: limits for cpu and memory, and requests that are equal or missing (then they equal the limits).
    BestEffort: nothing at all. Burstable: everything else.
    """
    # lab:begin
    requests, limits = resources.get("requests") or {}, resources.get("limits") or {}
    if not requests and not limits:
        return "BestEffort"
    if all(name in limits and requests.get(name, limits[name]) == limits[name] for name in ("cpu", "memory")):
        return "Guaranteed"
    return "Burstable"
    # lab:end


def schedule(pods, nodes):
    """{pod: node or None}. pods: {name: (cpu, memory)}, nodes: {name: (cpu, memory)} with what is free.

    Pods are placed in the given order on the node that has the most CPU left after placing; with equal values the first name wins.
    """
    # lab:begin None means Pending.
    free, result = dict(nodes), {}
    for name, (cpu, memory) in pods.items():
        fitting = [(-(have_cpu - cpu), node) for node, (have_cpu, have_memory) in free.items() if have_cpu >= cpu and have_memory >= memory]
        node = min(fitting)[1] if fitting else None
        if node:
            free[node] = free[node][0] - cpu, free[node][1] - memory
        result[name] = node
    return result
    # lab:end


def restart_after(probe):
    """The most seconds from the moment a container gets stuck until the kubelet gives up on it.

    In the worst case it gets stuck just after a good answer. Then failureThreshold probes follow, one each periodSeconds, and the
    last one waits for timeoutSeconds. Defaults: period 10, timeout 1, threshold 3.
    """
    # lab:begin
    return probe.get("periodSeconds", 10) * probe.get("failureThreshold", 3) + probe.get("timeoutSeconds", 1)
    # lab:end
