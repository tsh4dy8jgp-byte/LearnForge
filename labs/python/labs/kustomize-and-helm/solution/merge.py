"""The heart of Kustomize: a patch names only what is different."""


def merge(base, patch):
    """A new value; base and patch stay unchanged.

    Maps are joined, and null (None) deletes a key. Lists whose entries are all maps with a "name" are joined by name: known entries
    are merged, new ones added at the end, and {"name": "x", "$patch": "delete"} removes one. Every other value is replaced.
    """
    # lab:begin
    if isinstance(base, dict) and isinstance(patch, dict):
        result = dict(base)
        for key, value in patch.items():
            if value is None:
                result.pop(key, None)
            else:
                result[key] = merge(base[key], value) if key in base else merge({}, value) if isinstance(value, dict) else value
        return result
    if named(base) and named(patch):
        result = {item["name"]: item for item in base}
        for item in patch:
            if item.get("$patch") == "delete":
                result.pop(item["name"], None)
            else:
                result[item["name"]] = merge(result.get(item["name"], {}), item)
        return list(result.values())
    return patch
    # lab:end


def named(value):
    """True for a list that is not empty and whose entries are all maps with a name."""
    return isinstance(value, list) and bool(value) and all(isinstance(item, dict) and "name" in item for item in value)
