# Labs for the Python course

67 of the 70 stops of the [Python course](../../packs/python.json) have a lab here. You write code in your own editor, and `lab.py` tests it step by step on your own computer. The other three stops are cross-checks, which you do in LearnForge.

LearnForge itself never runs your code. The results of a lab stay on your computer and do not change your mastery in the app; the practice questions of each stop do that.

## Start

You need Python 3.13 or newer. Run everything in this folder.

```sh
python lab.py list                    # every lab, in the order of the course
python lab.py start first-programs    # copies starter files to work/first-programs
python lab.py check first-programs    # tests your files and says what is missing
python lab.py solution first-programs # prints a model solution
```

You only edit files in `work/`. Git ignores that folder. `start` never overwrites your files; `start NAME --again` moves them to `work/NAME.old` and gives you fresh ones.

`check` prints one line for each step: `ok`, `miss` with the reason, `TODO` for a part you have not written, or `skip` if a tool is missing. A check stops after two minutes, or ten with Docker or a cluster.

From the stop **Testing** onwards the labs need packages. Install them in a virtual environment:

```sh
python -m venv .venv
. .venv/bin/activate                  # Windows: .venv\Scripts\activate
python -m pip install -r requirements.txt
```

## What you need, part by part

| Stops | Needs |
| --- | --- |
| First programs to Project: a search library | Python 3.13 or newer. Windows, macOS or Linux |
| Databases and Flask | The packages above. SQLite is part of Python; PostgreSQL is optional |
| Docker and Kubernetes | macOS, Linux or Windows with WSL. Every lab checks your files without Docker or a cluster, and does more with them |

## Checks with real tools

The checks below are off until you set a variable. They take longer, and they start and remove containers or namespaces of their own.

| Variable | What it does |
| --- | --- |
| `LAB_DATABASE_URL` | Runs the database labs on PostgreSQL too, for example `postgresql+psycopg://postgres:postgres@127.0.0.1:5432/postgres`. Every run creates a database of its own and removes it. Never name a server that holds data you need |
| `LAB_DOCKER=1` | Builds and starts your images |
| `LAB_CLUSTER=1` | Applies your files to the cluster of your present kubectl context, in a new namespace. It refuses if the context does not look like a cluster on your computer. For another cluster write the name of its context instead of `1` |
| `LAB_GATEWAY=1` | With `LAB_CLUSTER`: also sends requests through a Gateway. Needs a Gateway controller with a GatewayClass, as the stop **Services and gateways** describes |
| `LAB_KUBECTL` | Another path to kubectl |
| `LAB_HELM` | Another command for Helm. `{here}` stands for the folder with your chart: `docker run --rm -v {here}:/work -w /work alpine/helm` |
| `LAB_DOCKER_BUILD` | More options for `docker build`, for example behind a proxy |
| `LAB_IMAGE` | The Compose lab uses this image instead of building one |

```sh
LAB_DOCKER=1 python lab.py check dockerfiles
LAB_CLUSTER=1 python lab.py check health-and-scaling
```

The Kubernetes labs use the images `tea:1.0.0` and `tea:1.1.0`, which you build in the Docker stops, and the capstone uses `booking:1.1.0`. A kind cluster does not see the images of Docker until you load them: `kind load docker-image tea:1.0.0 --name course`.

The lab **Security in the cluster** tests network policies. The API accepts a policy on every cluster, but only some network plugins enforce it. The check tells you if yours does not.

## For authors

```sh
python lab.py verify                  # every solution passes its check, and no starter does
python verify_course.py               # every example and every key "What does it print?" is still right
```

- `labs/NAME/solution/` holds the model solution. `check.py` tests the learner's files; the first line of each test's docstring is the name of the step.
- The starter files come from the solution. `# lab:begin TODO ...` to `# lab:end` becomes a TODO, and `# lab:give ...` in between is code that the learner gets. A file that is all exercise starts out missing. A `starter/` folder replaces this for a lab that needs it.
- `labs/order.json` is the order of the course.
- `support/` holds helpers for the checks: a reader for Dockerfiles, one for Kubernetes files, and one that works on a real cluster.
- `experiments/` holds the programs that produced the result tables of the three cross-checks.
