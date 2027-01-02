.DEFAULT_GOAL := setup
.PHONY: install setup dev test installer-test build check-content browser-test api-types check-api-types setup-labs check-labs check-dotnet-labs setup-flashcards test-flashcard-exports
install:
	bash scripts/install.sh
setup-flashcards:
	python3 -m venv .venv-flashcards
	.venv-flashcards/bin/pip install -r tools/flashcards/requirements.txt
test-flashcard-exports:
	dotnet build tools/cli --no-restore
	.venv-flashcards/bin/pip install -r tools/flashcards/requirements-test.txt
	.venv-flashcards/bin/python -m unittest discover -s tools/flashcards -v
setup-labs:
	python3 -m venv labs/python/.venv
	labs/python/.venv/bin/pip install -r labs/python/requirements.txt
check-labs:
	cd labs/python && .venv/bin/python verify_course.py && .venv/bin/python lab.py verify
check-dotnet-labs:
	cd labs/dotnet && dotnet test Labs.slnx && ./lab verify-course && ./lab verify
setup:
	bash scripts/install.sh --install-only
dev:
	bash scripts/dev.sh
test:
	dotnet test LearnForge.slnx
installer-test:
	node --test scripts/tests/*.test.mjs
build:
	dotnet build LearnForge.slnx -c Release
	npm run build --prefix apps/web
check-content:
	dotnet run --project tools/cli -- check packs/reasoning-foundations.json
	dotnet run --project tools/cli -- check packs/evidence-lab.json
	dotnet run --project tools/cli -- check packs/recall-foundations.json
	dotnet run --project tools/cli -- lint packs/data-engineering.json --strict
	dotnet run --project tools/cli -- check packs/data-engineering.design.json
	dotnet run --project tools/cli -- lint packs/microsoft-foundry.json --strict
	dotnet run --project tools/cli -- check packs/microsoft-foundry.design.json
	dotnet run --project tools/cli -- lint packs/python.json --strict
	dotnet run --project tools/cli -- check packs/python.design.json
	dotnet run --project tools/cli -- lint packs/dotnet-test-automation.json --strict
	dotnet run --project tools/cli -- check packs/dotnet-test-automation.design.json
	dotnet run --project tools/cli -- lint packs/activity-sampler.json --strict
	dotnet run --project tools/cli -- check docs/examples/exam-sample.json
	dotnet run --project tools/cli -- check docs/examples/flashcards-sample.json
	dotnet run --project tools/cli -- lint docs/examples/exam-sample.json --strict
	dotnet run --project tools/cli -- check marketplace/packs/study-habits.json
	dotnet run --project tools/cli -- check marketplace/packs/recall-foundations.json
	dotnet run --project tools/cli -- check marketplace/packs/web-foundations.json
	dotnet run --project tools/cli -- lint marketplace/packs/study-habits.json --strict
browser-test:
	cd apps/web && npx playwright test
api-types:
	dotnet build apps/api/LearnForge.Api.csproj -p:OpenApiGenerateDocumentsOnBuild=true
	npm run api:types --prefix apps/web
check-api-types: api-types
	git diff --exit-code -- apps/web/openapi apps/web/src/app/generated
