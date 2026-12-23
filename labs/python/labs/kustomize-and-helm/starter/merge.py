"""The heart of Kustomize: a patch names only what is different."""


def merge(base, patch):
    """A new value; base and patch stay unchanged.

    Maps are joined, and null (None) deletes a key. Lists whose entries are all maps with a "name" are joined by name: known entries
    are merged, new ones added at the end, and {"name": "x", "$patch": "delete"} removes one. Every other value is replaced.
    """
    # TODO 
    raise NotImplementedError


def named(value):
    """True for a list that is not empty and whose entries are all maps with a name."""
    return isinstance(value, list) and bool(value) and all(isinstance(item, dict) and "name" in item for item in value)
