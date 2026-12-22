#!/bin/zsh
# Runs the prayer time tests (Tests/macOS) against the app's own sources.
set -e
cd "$(dirname "$0")"
OUT=$(mktemp -d)
trap 'rm -rf "$OUT"' EXIT
SOURCES=(Sources/*.swift)
SOURCES=(${SOURCES:#Sources/main.swift})   # the tests have their own main.swift
swiftc -swift-version 5 $SOURCES ../Tests/macOS/main.swift -o "$OUT/tests"
"$OUT/tests"
