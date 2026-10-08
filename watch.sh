#!/bin/sh
# Prevents VS Code C# Dev Kit (v11.1.3) from injecting its .NET 10 targets
# into the build when running under the .NET 8 SDK.
cd "$(dirname "$0")/InvoiceMS.Web"
env -u CustomAfterMicrosoftCommonTargets -u EnableProjectDataOnBuild dotnet watch run
