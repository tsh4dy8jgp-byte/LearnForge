"""Names the cause of a fault from the state of a pod."""

import signal

IMAGE = {"ErrImagePull", "ImagePullBackOff", "InvalidImageName", "ErrImageNeverPull"}
CONFIG = {"CreateContainerConfigError", "CreateContainerError"}


def explain(code):
    """0 -> "finished", 126 -> "not executable", 127 -> "command not found", above 128 -> the name of the signal such as "SIGKILL", other -> "error"."""
    # TODO signal.Signals(9).name is "SIGKILL"
    raise NotImplementedError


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
    # TODO state and lastState have one key each: waiting, running or terminated.
    raise NotImplementedError


def follow(service, pods):
    """Where does the way from a Service to a pod break? "selector", "not ready", "port" or "ok".

    pods: [{"labels", "ready", "ports": {name: number}}]. Look at the first port of the Service. "port": no fitting pod that is
    ready has the targetPort, neither by name nor by number. Without targetPort it is the same as port.
    """
    # TODO 
    raise NotImplementedError
