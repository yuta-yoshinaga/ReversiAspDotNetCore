.PHONY: build run test lint coverage hooks-test
build:
	bash scripts/dotnet.sh build ReversiAspDotNetCore.sln
run:
	docker build -t reversiaspdotnetcore .
	docker run --rm -e PORT=8080 -p 8080:8080 reversiaspdotnetcore
test:
	bash scripts/test.sh
lint:
	bash scripts/lint.sh
coverage:
	bash .claude/skills/coverage-gate/scripts/coverage-gate.sh
hooks-test:
	bash scripts/hooks-test.sh
