"""Reads Kubernetes manifests and finds mistakes without a cluster.

kube_fields.json holds the names and types of the fields of the kinds in this course. It was exported from the
OpenAPI description of Kubernetes 1.37 and Gateway API (both Apache License 2.0). The server knows many more rules,
so also try `kubectl apply --dry-run=server`.
"""

import json
import re
from decimal import Decimal
from pathlib import Path

import yaml

FIELDS = json.loads(Path(__file__).with_name("kube_fields.json").read_text(encoding="utf-8"))
QUANTITY = re.compile(r"^([0-9.]+)(m|k|M|G|T|Ki|Mi|Gi|Ti|)$")
UNITS = {"m": Decimal("0.001"), "": 1, "k": 10**3, "M": 10**6, "G": 10**9, "T": 10**12, "Ki": 2**10, "Mi": 2**20, "Gi": 2**30, "Ti": 2**40}
NAME = re.compile(r"^[a-z0-9]([-a-z0-9.]*[a-z0-9])?$")


class StrictLoader(yaml.SafeLoader):
    """PyYAML silently keeps the last of two equal keys. That hides mistakes."""


def _mapping(loader, node, deep=False):
    keys = [loader.construct_object(key, deep=True) for key, _ in node.value]
    twice = {str(key) for key in keys if keys.count(key) > 1}
    if twice:
        raise yaml.constructor.ConstructorError(None, None, f"the key {', '.join(sorted(twice))} appears twice", node.start_mark)
    return yaml.SafeLoader.construct_mapping(loader, node, deep=True)


StrictLoader.add_constructor(yaml.resolver.BaseResolver.DEFAULT_MAPPING_TAG, _mapping)


def parse(text):
    """All documents of a YAML text."""
    return [document for document in yaml.load_all(text, Loader=StrictLoader) if document]


def load(*paths):
    """All documents of the files, and of all .yaml files in the folders."""
    documents = []
    for path in map(Path, paths):
        for file in sorted(path.rglob("*.yaml")) if path.is_dir() else [path]:
            documents += parse(file.read_text(encoding="utf-8"))
    return documents


def quantity(value):
    """Decimal value of "250m", "64Mi" or 1. Raise ValueError if it is none."""
    match = QUANTITY.match(str(value))
    if not match:
        raise ValueError(f"{value} is no quantity")
    return Decimal(match[1]) * UNITS[match[2]]


def _check(value, kind, path, problems):
    if isinstance(kind, list):
        if not isinstance(value, list):
            return problems.append(f"{path} must be a list")
        for number, item in enumerate(value):
            _check(item, kind[0], f"{path}[{number}]", problems)
    elif isinstance(kind, dict):
        if not isinstance(value, dict):
            return problems.append(f"{path} must be a map")
        for key, item in value.items():
            _check(item, kind["*"], f"{path}.{key}", problems)
    elif kind in FIELDS["types"]:
        definition = FIELDS["types"][kind]
        if not isinstance(definition, dict) or "f" not in definition:
            return _check(value, definition, path, problems)
        if not isinstance(value, dict):
            return problems.append(f"{path} must be a map")
        for key, item in value.items():
            if key not in definition["f"]:
                problems.append(f"{path}.{key}: there is no such field")
            elif item is not None:
                _check(item, definition["f"][key], f"{path}.{key}", problems)
        problems += [f"{path}.{key} is missing" for key in definition.get("r", []) if value.get(key) is None]
    elif kind == "string" and not isinstance(value, str):
        problems.append(f"{path} must be a text, put {value} in quotes")
    elif kind.startswith("|") and value not in kind[1:].split("|"):
        problems.append(f"{path} must be one of {kind[1:].replace('|', ', ')}")
    elif kind in ("integer", "number") and (isinstance(value, bool) or not isinstance(value, int | float)):
        problems.append(f"{path} must be a number")
    elif kind == "boolean" and not isinstance(value, bool):
        problems.append(f"{path} must be true or false")
    elif kind == "intstr" and not isinstance(value, int | str):
        problems.append(f"{path} must be a number or a text")
    elif kind == "quantity":
        try:
            quantity(value)
        except ValueError as error:
            problems.append(f"{path}: {error}")


def title(document):
    return f"{document.get('kind')}/{(document.get('metadata') or {}).get('name')}"


def problems(documents):
    """Unknown, missing and wrong fields, and labels that do not fit within one object."""
    found = []
    for document in documents:
        kind = FIELDS["kinds"].get(f"{document.get('apiVersion')}/{document.get('kind')}")
        if kind is None:
            found.append(f"{title(document)}: apiVersion {document.get('apiVersion')} and kind {document.get('kind')} do not belong together")
            continue
        mistakes = []
        _check(document, kind, title(document), mistakes)
        if not NAME.match(str((document.get("metadata") or {}).get("name"))):
            mistakes.append(f"{title(document)}: a name has small letters, digits and hyphens")
        if document["kind"] in ("Deployment", "StatefulSet", "DaemonSet") and not mistakes:
            wanted = document["spec"]["selector"].get("matchLabels", {})
            if not wanted or not matches(wanted, pod(document)["metadata"].get("labels")):
                mistakes.append(f"{title(document)}: spec.selector does not fit the labels of the template")
        found += mistakes
    return found


def find(documents, kind, name=None):
    """The one object of this kind. Raise AssertionError with a readable text if there is none or more than one."""
    found = [d for d in documents if d.get("kind") == kind and name in (None, d["metadata"]["name"])]
    what = f"{kind}{f' with the name {name}' if name else ''}"
    assert len(found) == 1, f"expected one {what}, found {len(found)}"
    return found[0]


def pod(document):
    """The pod template of a workload, or the pod itself."""
    spec = document["spec"]
    if document["kind"] == "CronJob":
        spec = spec["jobTemplate"]["spec"]
    return document if document["kind"] == "Pod" else spec["template"]


def workloads(documents):
    return [d for d in documents if d["kind"] in ("Deployment", "StatefulSet", "DaemonSet", "Job", "CronJob", "Pod")]


def container(document, name=None):
    """The container with this name, or the first one."""
    found = [c for c in pod(document)["spec"]["containers"] if name in (None, c["name"])]
    assert found, f"{title(document)} has no container {name}"
    return found[0]


def matches(selector, labels):
    return bool(selector) and all((labels or {}).get(key) == value for key, value in selector.items())


def environment(document, name=None):
    """{name: value or the dict valueFrom} of one container."""
    return {item["name"]: item.get("value", item.get("valueFrom")) for item in container(document, name).get("env", [])}


def broken_references(documents):
    """Names that point to nothing: selectors, ports, config maps, secrets, claims, service accounts, backends."""
    found, names = [], {(d["kind"], d["metadata"]["name"]) for d in documents}
    pods = [(d, pod(d)) for d in workloads(documents)]

    def need(kind, name, where):
        if (kind, name) not in names:
            found.append(f"{where} uses the {kind} {name}, which does not exist")

    for document, template in pods:
        where, spec = title(document), template["spec"]
        containers = spec["containers"] + spec.get("initContainers", [])
        if spec.get("serviceAccountName", "default") != "default":
            need("ServiceAccount", spec["serviceAccountName"], where)
        volumes = {volume["name"]: volume for volume in spec.get("volumes", [])}
        claims = {claim["metadata"]["name"] for claim in document["spec"].get("volumeClaimTemplates", [])} if document["kind"] == "StatefulSet" else set()
        for volume in volumes.values():
            for key, kind, field in (("configMap", "ConfigMap", "name"), ("secret", "Secret", "secretName"), ("persistentVolumeClaim", "PersistentVolumeClaim", "claimName")):
                if key in volume and not volume[key].get("optional"):
                    need(kind, volume[key][field], where)
        for item in containers:
            for mount in item.get("volumeMounts", []):
                if mount["name"] not in volumes and mount["name"] not in claims:
                    found.append(f"{where} mounts {mount['name']}, but has no such volume")
            sources = [(entry, "Ref") for entry in item.get("envFrom", [])] + [(entry.get("valueFrom", {}), "KeyRef") for entry in item.get("env", [])]
            for source, end in sources:
                for key, kind in ((f"configMap{end}", "ConfigMap"), (f"secret{end}", "Secret")):
                    if key in source and not source[key].get("optional"):
                        need(kind, source[key]["name"], where)
                        if "key" in source[key] and (kind, source[key]["name"]) in names:
                            holder = find(documents, kind, source[key]["name"])
                            if source[key]["key"] not in {**holder.get("data", {}), **holder.get("stringData", {})}:
                                found.append(f"{where} uses the key {source[key]['key']} of {title(holder)}, which does not exist")
            ports = {port.get("name") for port in item.get("ports", [])} | {port["containerPort"] for port in item.get("ports", [])}
            for probe in ("livenessProbe", "readinessProbe", "startupProbe"):
                port = (item.get(probe, {}).get("httpGet") or item.get(probe, {}).get("tcpSocket") or {}).get("port")
                if port is not None and port not in ports:
                    found.append(f"{where}: {probe} asks port {port}, which the container does not name")
    for service in (d for d in documents if d["kind"] == "Service" and d["spec"].get("selector")):
        chosen = [template for _, template in pods if matches(service["spec"]["selector"], template.get("metadata", {}).get("labels"))]
        if not chosen:
            found.append(f"{title(service)} selects no pods")
        for template in chosen:
            ports = [port for item in template["spec"]["containers"] for port in item.get("ports", [])]
            for port in service["spec"]["ports"]:
                if port.get("targetPort", port["port"]) not in {p.get("name") for p in ports} | {p["containerPort"] for p in ports}:
                    found.append(f"{title(service)} sends to port {port.get('targetPort', port['port'])}, which its pods do not name")
    services = {d["metadata"]["name"]: {port["port"] for port in d["spec"]["ports"]} for d in documents if d["kind"] == "Service"}
    for route in (d for d in documents if d["kind"] == "HTTPRoute"):
        for backend in (b for rule in route["spec"].get("rules", []) for b in rule.get("backendRefs", [])):
            if backend["name"] not in services:
                found.append(f"{title(route)} sends to the Service {backend['name']}, which does not exist")
            elif backend.get("port") not in services[backend["name"]]:
                found.append(f"{title(route)} sends to port {backend.get('port')} of {backend['name']}, which has {sorted(services[backend['name']])}")
    for scaler in (d for d in documents if d["kind"] == "HorizontalPodAutoscaler"):
        need(scaler["spec"]["scaleTargetRef"]["kind"], scaler["spec"]["scaleTargetRef"]["name"], title(scaler))
    for budget in (d for d in documents if d["kind"] == "PodDisruptionBudget"):
        if not any(matches(budget["spec"].get("selector", {}).get("matchLabels"), template.get("metadata", {}).get("labels")) for _, template in pods):
            found.append(f"{title(budget)} selects no pods")
    for binding in (d for d in documents if d["kind"] == "RoleBinding"):
        if binding["roleRef"]["kind"] == "Role":
            need("Role", binding["roleRef"]["name"], title(binding))
        for subject in binding.get("subjects", []):
            if subject["kind"] == "ServiceAccount":
                need("ServiceAccount", subject["name"], title(binding))
    return found
