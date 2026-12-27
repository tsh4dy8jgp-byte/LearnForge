"""The heart of a Deployment, without a cluster."""

import math
from dataclasses import dataclass


@dataclass(frozen=True)
class Pod:
    name: str
    version: str
    ready: bool = True


def reconcile(wanted, pods):
    """(number of pods to start, names of pods to stop). Pods that are not ready are stopped first, then the last by name."""
    # lab:begin
    extra = max(0, len(pods) - wanted)
    order = sorted(pods, key=lambda pod: pod.name, reverse=True)
    order.sort(key=lambda pod: pod.ready)
    return max(0, wanted - len(pods)), [pod.name for pod in order[:extra]]
    # lab:end


def limits(replicas, surge, unavailable):
    """(most pods at the same time, fewest ready pods). Values are numbers or texts such as "25%".

    A percentage of surge is rounded up, one of unavailable down. If both are 0, nothing could move: then one may be unavailable.
    """
    # lab:begin
    def number(value, rounding):
        return rounding(replicas * int(value[:-1]) / 100) if isinstance(value, str) else value

    more, fewer = number(surge, math.ceil), number(unavailable, math.floor)
    if more == fewer == 0:
        fewer = 1
    return replicas + more, max(0, replicas - fewer)
    # lab:end


def rolling_step(replicas, version, pods, most, fewest):
    """One look at the pods: (number of new pods to start, names of old pods to stop).

    Start as many new ones as the upper limit allows. Stop old ones only as far as enough ready pods remain; old pods that are
    not ready can always go. The new pods count as started, but not as ready.
    """
    # lab:begin
    new = [pod for pod in pods if pod.version == version]
    old = [pod for pod in pods if pod.version != version]
    start = max(0, min(replicas - len(new), most - len(pods)))
    broken = [pod.name for pod in old if not pod.ready]
    spare = sum(pod.ready for pod in pods) - fewest
    healthy = [pod.name for pod in old if pod.ready][: max(0, spare)]
    return start, broken + healthy
    # lab:end


def rollout(replicas, version, pods, most, fewest, becomes_ready, steps=100):
    """Repeat rolling_step until nothing changes. Return (pods at the end, [(all pods, ready pods) after each step]).

    New pods are called <version>-1, <version>-2 and so on. After each step a new pod is ready if becomes_ready(version) is true.
    """
    # lab:begin
    pods, history, count = list(pods), [], 0
    for _ in range(steps):
        start, stop = rolling_step(replicas, version, pods, most, fewest)
        if not start and not stop:
            break
        pods = [pod for pod in pods if pod.name not in stop]
        for _ in range(start):
            count += 1
            pods.append(Pod(f"{version}-{count}", version, False))
        history.append((len(pods), sum(pod.ready for pod in pods)))
        pods = [Pod(pod.name, pod.version, pod.ready or (pod.version == version and becomes_ready(version))) for pod in pods]
    return pods, history
    # lab:end
