import json


LOCAL_ENDPOINTS = {
    "ollama": "http://127.0.0.1:11434/v1",
    "llamacpp": "http://127.0.0.1:8080/v1",
}


def select_model(provider, override, provider_name="ollama"):
    if provider_name not in LOCAL_ENDPOINTS:
        raise ValueError("Unsupported provider")
    expected_url = LOCAL_ENDPOINTS[provider_name]
    if not isinstance(provider, dict):
        raise ValueError("provider must be a dict")

    options = provider.get("options")
    if not isinstance(options, dict):
        raise ValueError("provider['options'] must be a dict")

    base_url = options.get("baseURL")
    if base_url != expected_url:
        raise ValueError("baseURL mismatch")

    models = provider.get("models")
    if not isinstance(models, dict):
        raise ValueError("provider['models'] must be a dict")

    model_keys = list(models.keys())
    if override is None:
        if len(model_keys) == 1:
            short = model_keys[0]
        else:
            raise ValueError("exactly one model required when override is None")
    else:
        if not isinstance(override, str) or not override.startswith(provider_name + "/"):
            raise ValueError("Invalid model provider prefix")
        short = override[len(provider_name) + 1:]
        if short not in models:
            raise ValueError("override model not in provider models")

    model_entry = models[short]
    if not isinstance(model_entry, dict):
        raise ValueError("model entry must be a dict")

    return (provider_name + "/" + short, model_entry)


def worker_text(stdout):
    if not isinstance(stdout, str):
        raise ValueError("stdout must be a string")

    parts = []
    for line in stdout.splitlines():
        line = line.strip()
        if not line:
            continue
        try:
            obj = json.loads(line)
        except json.JSONDecodeError:
            continue

        if not isinstance(obj, dict):
            continue

        t = obj.get("type")
        if t in ("error", "provider_error"):
            raise RuntimeError(f"Error event: {json.dumps(obj)}")
        elif t == "text":
            part = obj.get("part")
            if isinstance(part, dict):
                text = part.get("text")
                if isinstance(text, str):
                    parts.append(text)

    return "".join(parts)


def decode_files(raw, outputs):
    if not isinstance(raw, str):
        raise ValueError("raw must be a string")

    text = raw.strip()
    if text.startswith("```"):
        lines = text.split("\n")
        if len(lines) >= 3 and lines[0].startswith("```"):
            # Find closing fence
            for i in range(1, len(lines)):
                if lines[i].strip() == "```":
                    text = "\n".join(lines[1:i])
                    break
        else:
            # Malformed fence
            raise ValueError("Malformed markdown fence")

    try:
        data = json.loads(text)
    except json.JSONDecodeError:
        raise ValueError("Invalid JSON")

    if not isinstance(data, dict):
        raise ValueError("JSON must be an object")

    if set(data.keys()) != set(outputs):
        raise ValueError("Keys mismatch")

    for k, v in data.items():
        if not isinstance(v, str):
            raise ValueError(f"Value for key {k} must be a string")

    return data
