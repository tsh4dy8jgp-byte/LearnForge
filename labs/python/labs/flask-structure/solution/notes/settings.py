"""Reads settings once and refuses values that make no sense."""


def load(config, env):
    """Defaults, then the environment, then config. Raise ValueError that names every wrong setting."""
    values = {"MAX_NOTES": 100, **{name: env[name] for name in ("SECRET_KEY", "MAX_NOTES") if name in env}, **config}
    problems = []
    if not values.get("SECRET_KEY"):
        if values.get("TESTING"):
            values["SECRET_KEY"] = "only for tests"
        else:
            problems.append("SECRET_KEY is missing")
    try:
        values["MAX_NOTES"] = int(values["MAX_NOTES"])
        if values["MAX_NOTES"] < 1:
            raise ValueError
    except ValueError:
        problems.append("MAX_NOTES must be a number from 1 on")
    if problems:
        raise ValueError("; ".join(problems))
    return values
