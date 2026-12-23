"""Names the cause of a fault from the state of a pod."""

import signal

IMAGE = {"ErrImagePull", "ImagePullBackOff", "InvalidImageName", "ErrImageNeverPull"}
CONFIG = {"CreateContainerConfigError", "CreateContainerError"}


def explain(code):
    """0 -> "finished", 126 -> "not executable", 127 -> "command not found", above 128 -> the name of the signal such as "SIGKILL", other -> "error"."""
    # lab:begin signal.Signals(9).name is "SIGKILL"
    if code > 128:
        return signal.Signals(code - 128).name
    return {0: "finished", 126: "not executable", 127: "command not found"}.get(code, "error")
    # lab:end


def reason(pod):
    """One word for a pod as in kubectl get pod NAME -o json. The first line that fits wins:

    "scheduling"  the condition PodScheduled is False
    "image"       a container waits with a reason from IMAGE
    "config"      a container waits with a reason from CONFIG
    "memory"      a container was ended as OOMKilled, now or the last time
    "crash"       it ended with an error of its own, now or the last time: a code that is neither 0 nor above 128
    "stopped"     it was started again although it ended with 0 or by a signal: look at the liveness probe
    "not ready"   it runs, but is not ready
    "starting"    it has no state yet, or waits for another reason
    "ok"          all containers are ready
    """
    # lab:begin state and lastState have one key each: waiting, running or terminated.
    status = pod["status"]
    if any(c["type"] == "PodScheduled" and c["status"] == "False" for c in status.get("conditions", [])):
        return "scheduling"
    containers = status.get("containerStatuses", [])
    waiting = {c.get("state", {}).get("waiting", {}).get("reason") for c in containers}
    ended = [state["terminated"] for c in containers for state in (c.get("state", {}), c.get("lastState", {})) if "terminated" in state]
    codes = [e["exitCode"] for e in ended]
    if waiting & IMAGE:
        return "image"
    if waiting & CONFIG:
        return "config"
    if any(e.get("reason") == "OOMKilled" for e in ended):
        return "memory"
    if any(0 < code <= 128 for code in codes):
        return "crash"
    if codes and any(c.get("restartCount") for c in containers):
        return "stopped"
    if containers and all(c.get("ready") for c in containers):
        return "ok"
    if any("running" in c.get("state", {}) for c in containers):
        return "not ready"
    return "starting"
    # lab:end


def follow(service, pods):
    """Where does the way from a Service to a pod break? "selector", "not ready", "port" or "ok".

    pods: [{"labels", "ready", "ports": {name: number}}]. Look at the first port of the Service. "port": no fitting pod that is
    ready has the targetPort, neither by name nor by number. Without targetPort it is the same as port.
    """
    # lab:begin
    spec = service["spec"]
    fitting = [pod for pod in pods if spec["selector"].items() <= pod["labels"].items()]
    if not fitting:
        return "selector"
    ready = [pod for pod in fitting if pod["ready"]]
    if not ready:
        return "not ready"
    target = spec["ports"][0].get("targetPort", spec["ports"][0]["port"])
    if not any(target in pod["ports"] or target in pod["ports"].values() for pod in ready):
        return "port"
    return "ok"
    # lab:end
