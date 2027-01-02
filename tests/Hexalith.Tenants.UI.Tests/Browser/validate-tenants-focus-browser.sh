#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
project_root="$(cd -- "$script_dir/../../.." && pwd)"
# Resolve caller-supplied paths before running the checked-in helpers from the repository root.
if [[ -n "${CHROMIUM_BIN:-}" && "$CHROMIUM_BIN" != /* ]]; then
    CHROMIUM_BIN="$PWD/$CHROMIUM_BIN"
fi
if [[ -n "${TENANTS_HEADLESS_SHELL:-}" && "$TENANTS_HEADLESS_SHELL" != /* ]]; then
    TENANTS_HEADLESS_SHELL="$PWD/$TENANTS_HEADLESS_SHELL"
fi
if [[ -n "${TMPDIR:-}" && "$TMPDIR" != /* ]]; then
    TMPDIR="$PWD/$TMPDIR"
fi
cd "$project_root"
harness_path="$script_dir/tenants-focus-browser-validation.html"
build_configuration="${TENANTS_BROWSER_BUILD_CONFIGURATION:-}"
if [[ -z "$build_configuration" ]]; then
    if [[ ! -d "$project_root/src/Hexalith.Tenants.UI/obj/Debug" && -d "$project_root/src/Hexalith.Tenants.UI/obj/Release" ]]; then
        build_configuration="Release"
    else
        build_configuration="Debug"
    fi
fi
target_framework="$(dotnet msbuild "$project_root/src/Hexalith.Tenants.UI/Hexalith.Tenants.UI.csproj" -nologo "-p:Configuration=$build_configuration" -getProperty:TargetFramework)"
[[ "$target_framework" == "net11.0" ]] || { echo "The current browser host must target net11.0." >&2; exit 1; }
focus_module_path="$project_root/src/Hexalith.Tenants.UI/wwwroot/js/tenantsFocus.js"
correction_css_path="$project_root/src/Hexalith.Tenants.UI/obj/${build_configuration}/${target_framework}/scopedcss/Components/Tenants/Audit/GlobalAdministratorCorrectionPanel.razor.rz.scp.css"
receipt_css_path="$project_root/src/Hexalith.Tenants.UI/obj/${build_configuration}/${target_framework}/scopedcss/Components/Tenants/Audit/AuditEvidenceReceipt.razor.rz.scp.css"
availability_css_path="$project_root/src/Hexalith.Tenants.UI/obj/${build_configuration}/${target_framework}/scopedcss/Components/Tenants/Audit/AuditAvailabilityState.razor.rz.scp.css"
page_css_path="$project_root/src/Hexalith.Tenants.UI/obj/${build_configuration}/${target_framework}/scopedcss/Components/Pages/GlobalAdministratorsPage.razor.rz.scp.css"
project_assets_path="$project_root/src/Hexalith.Tenants.UI/obj/project.assets.json"

if [[ ! -f "$harness_path" || ! -f "$focus_module_path" || ! -f "$correction_css_path" || ! -f "$receipt_css_path" || ! -f "$availability_css_path" || ! -f "$page_css_path" || ! -f "$project_assets_path" ]]; then
    echo "Focus validator inputs are missing." >&2
    exit 1
fi

fluent_module_path="$(python3 - "$project_assets_path" <<'PY'
import json
from pathlib import Path
import sys

assets = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))
package = next(
    (name for name in assets["libraries"]
     if name.lower().startswith("microsoft.fluentui.aspnetcore.components/")),
    None,
)
if package is None:
    raise SystemExit("The restored Fluent UI package was not found in project.assets.json.")
version = package.split("/", 1)[1]
package_root = next(iter(assets["packageFolders"]))
module = (
    Path(package_root)
    / "microsoft.fluentui.aspnetcore.components"
    / version
    / "staticwebassets"
    / "Microsoft.FluentUI.AspNetCore.Components.lib.module.js"
)
if not module.is_file():
    raise SystemExit(f"The restored Fluent UI browser module is missing: {module}")
print(module)
PY
)"

browser_path="${CHROMIUM_BIN:-}"
if [[ -z "$browser_path" ]]; then
    for candidate in google-chrome-stable google-chrome chromium chromium-browser; do
        if command -v "$candidate" >/dev/null 2>&1; then
            browser_path="$(command -v "$candidate")"
            break
        fi
    done
fi

if [[ -z "$browser_path" && -d "${HOME}/.cache/ms-playwright" ]]; then
    browser_path="$(find "${HOME}/.cache/ms-playwright" -type f \( -name chrome -o -name headless_shell \) -perm -u+x -print 2>/dev/null | sort | tail -n 1)"
fi

if [[ -z "$browser_path" || ! -x "$browser_path" ]]; then
    echo "Real Chromium is required. Set CHROMIUM_BIN to a Chromium or Chrome executable." >&2
    exit 1
fi

validation_tmp="$(mktemp -d -t tenants-focus-browser.XXXXXX)"
server_pid=""
declare -a queued_browser_pids=()
cleanup() {
    local pid
    for pid in "${queued_browser_pids[@]+"${queued_browser_pids[@]}"}"; do
        if [[ -n "$pid" ]]; then
            kill "$pid" >/dev/null 2>&1 || true
        fi
    done
    if [[ -n "$server_pid" ]]; then
        kill "$server_pid" >/dev/null 2>&1 || true
        wait "$server_pid" 2>/dev/null || true
    fi
    rm -rf -- "$validation_tmp"
}
trap cleanup EXIT

cp -- "$harness_path" "$validation_tmp/index.html"
cp -- "$focus_module_path" "$validation_tmp/tenantsFocus.js"
cp -- "$correction_css_path" "$validation_tmp/correction.css"
cp -- "$receipt_css_path" "$validation_tmp/receipt.css"
cp -- "$availability_css_path" "$validation_tmp/availability.css"
python3 - "$validation_tmp/availability.css" "$validation_tmp/availability-unstacked.css" <<'PY'
from pathlib import Path
import sys

source = Path(sys.argv[1]).read_text(encoding="utf-8")
marker = "@media (max-width: 767px)"
start = source.find(marker)
if start < 0 or "flex-direction: column !important;" not in source[start:]:
    raise SystemExit("Could not isolate the narrow availability stacking block for the mutation check.")
brace = source.index("{", start)
depth = 0
end = None
for index in range(brace, len(source)):
    if source[index] == "{":
        depth += 1
    elif source[index] == "}":
        depth -= 1
        if depth == 0:
            end = index + 1
            break
if end is None:
    raise SystemExit("Could not isolate the narrow availability stacking block for the mutation check.")
Path(sys.argv[2]).write_text(source[:start] + source[end:], encoding="utf-8")
PY
cp -- "$page_css_path" "$validation_tmp/global-admins.css"
cp -- "$fluent_module_path" "$validation_tmp/fluent-ui.js"
# FluentStack's flex layout ships in the Fluent bundle stylesheet, not as an inline style, so the shared
# availability fixture needs it to be production-equivalent.
fluent_css_path="$(dirname -- "$fluent_module_path")/Microsoft.FluentUI.AspNetCore.Components.bundle.scp.css"
if [[ ! -f "$fluent_css_path" ]]; then
    echo "The restored Fluent UI bundle stylesheet is missing: $fluent_css_path" >&2
    exit 1
fi
cp -- "$fluent_css_path" "$validation_tmp/fluent-ui.css"

cp -- "$page_css_path" "$validation_tmp/global-admins-inflow.css"
printf '\n.global-admins__remove-preview { position: static !important; }\n' >> "$validation_tmp/global-admins-inflow.css"
cp -- "$page_css_path" "$validation_tmp/global-admins-hidden.css"
printf '\n.global-admins__remove-preview { display: none !important; }\n' >> "$validation_tmp/global-admins-hidden.css"

python3 - "$validation_tmp/tenantsFocus.js" "$validation_tmp/tenantsFocus-return-true.js" <<'PY'
from pathlib import Path
import sys

source = Path(sys.argv[1]).read_text(encoding="utf-8")
start = source.index("export function focusElementById(")
brace = source.index("{", start)
signature = source[start:brace].rstrip()
depth = 0
end = None
for index in range(brace, len(source)):
    if source[index] == "{":
        depth += 1
    elif source[index] == "}":
        depth -= 1
        if depth == 0:
            end = index + 1
            break
if end is None:
    raise SystemExit("Could not isolate focusElementById for the mutation check.")
mutated = source[:start] + signature + " {\n  return true;\n}" + source[end:]
Path(sys.argv[2]).write_text(mutated, encoding="utf-8")
PY

validation_port="$(python3 - <<'PY'
import socket
with socket.socket() as listener:
    listener.bind(("127.0.0.1", 0))
    print(listener.getsockname()[1])
PY
)"
if [[ "${TENANTS_FOCUS_TEST_SERVER_START_FAILURE:-false}" == true ]]; then
    python3 -c 'raise SystemExit("forced focus-validator server startup failure")' \
        >"$validation_tmp/server.log" 2>&1 &
else
    python3 -m http.server "$validation_port" --bind 127.0.0.1 --directory "$validation_tmp" \
        >"$validation_tmp/server.log" 2>&1 &
fi
server_pid="$!"

validation_url="http://127.0.0.1:${validation_port}/index.html"
server_ready=false
for _ in $(seq 1 50); do
    if python3 - "$validation_url" <<'PY' >/dev/null 2>&1
import sys
import urllib.request
with urllib.request.urlopen(sys.argv[1], timeout=0.25) as response:
    if response.status != 200:
        raise SystemExit(1)
PY
    then
        server_ready=true
        break
    fi
    if ! kill -0 "$server_pid" >/dev/null 2>&1; then
        break
    fi
    sleep 0.05
done
if [[ "$server_ready" != true ]]; then
    echo "Focus validation server did not become ready at $validation_url." >&2
    sed -n '1,120p' "$validation_tmp/server.log" >&2
    exit 1
fi

# Bound real time as well as Chromium's virtual-time budget: a wedged browser must fail the lane.
browser_timeout_seconds="${TENANTS_FOCUS_BROWSER_TIMEOUT_SECONDS:-30}"
if [[ ! "$browser_timeout_seconds" =~ ^[1-9][0-9]*$ ]]; then
    echo "TENANTS_FOCUS_BROWSER_TIMEOUT_SECONDS must be a positive whole number." >&2
    exit 1
fi
# Hosted Chrome 153 never returns from --dump-dom. Capture through DevTools after
# the page reports its validation status. The matching headless shell is used when
# the workflow provides one; local Chrome remains the fallback.
dump_browser_path="$browser_path"
if [[ -n "${TENANTS_HEADLESS_SHELL:-}" ]]; then
    if [[ ! -x "$TENANTS_HEADLESS_SHELL" ]]; then
        echo "TENANTS_HEADLESS_SHELL is not executable: $TENANTS_HEADLESS_SHELL" >&2
        exit 1
    fi
    dump_browser_path="$TENANTS_HEADLESS_SHELL"
fi
if ! command -v node >/dev/null 2>&1; then
    echo "Node is required to capture the validation DOM." >&2
    exit 1
fi
run_chromium() {
    local scenario_name="$1"
    local output_path="$2"
    shift 2
    local exit_status
    if timeout --kill-after=5s "${browser_timeout_seconds}s" "$@" \
        >"$output_path" 2>"${output_path}.stderr"; then
        return 0
    else
        exit_status="$?"
        echo "Chromium scenario ${scenario_name} failed (exit ${exit_status}; bound ${browser_timeout_seconds}s)." >&2
        sed -n '1,120p' "${output_path}.stderr" >&2
        return "$exit_status"
    fi
}

dump_dom() {
    local scenario_name="$1"
    local output_path="$2"
    shift 2
    local url="${*: -1}"
    local chrome_args=()
    local arg
    for arg in "$@"; do
        if [[ "$arg" == "$url" || "$arg" == "--dump-dom" || "$arg" == --virtual-time-budget=* || "$arg" == --timeout=* ]]; then
            continue
        fi
        chrome_args+=("$arg")
    done
    run_chromium "$scenario_name" "$output_path" \
        node tests/Hexalith.Tenants.UI.Tests/Browser/dump-validation-dom.mjs \
        "$dump_browser_path" \
        "$url" \
        "${chrome_args[@]}"
}

run_browser() {
    local module_name="$1"
    local profile_name="$2"
    local output_path="$3"
    local css_name="${4:-global-admins.css}"
    local window_width="${5:-390}"
    local viewport="${6:-narrow}"
    local availability_css_name="${7:-availability.css}"
    local forced_colors="${8:-none}"
    local forced_color_arguments=()
    if [[ "$forced_colors" == active ]]; then
        forced_color_arguments+=(--force-high-contrast)
    fi
    local window_size_argument="--window-size=${window_width},800"
    if [[ -n "${TENANTS_FOCUS_BROWSER_INVOCATION_MARKER:-}" ]]; then
        printf '%s\n' "invoked" >"$TENANTS_FOCUS_BROWSER_INVOCATION_MARKER"
    fi
    dump_dom "$profile_name" "$output_path" \
        "${forced_color_arguments[@]}" \
        "$window_size_argument" \
        --user-data-dir="$validation_tmp/$profile_name" \
        --virtual-time-budget=3000 \
        --dump-dom \
        "${validation_url}?module=./${module_name}&css=./${css_name}&viewport=${viewport}&availabilityCss=./${availability_css_name}&forcedColors=${forced_colors}"
}

# The dumped DOM also serializes the harness script, its error messages, and its element ids, so a check for
# why a run passed or failed reads only the validation report.
validation_report_contains() {
    local report
    report="$(grep -o '<output id="validation-report">[^<]*' "$1" || true)"
    [[ "$report" == *"$2"* ]]
}

browser_jobs="${TENANTS_FOCUS_BROWSER_JOBS:-}"
if [[ -z "$browser_jobs" ]]; then
    browser_jobs="$(nproc 2>/dev/null || echo 4)"
    if (( browser_jobs > 4 )); then
        browser_jobs=4
    fi
fi
if [[ ! "$browser_jobs" =~ ^[1-9][0-9]*$ ]]; then
    echo "TENANTS_FOCUS_BROWSER_JOBS must be a positive whole number." >&2
    exit 1
fi

queue_browser_job() {
    while (( ${#queued_browser_pids[@]} >= browser_jobs )); do
        local next_pids=()
        local pid
        for pid in "${queued_browser_pids[@]+"${queued_browser_pids[@]}"}"; do
            if kill -0 "$pid" 2>/dev/null; then
                next_pids+=("$pid")
            else
                wait "$pid" || return 1
            fi
        done
        queued_browser_pids=("${next_pids[@]+"${next_pids[@]}"}")
        if (( ${#queued_browser_pids[@]} >= browser_jobs )); then
            sleep 0.05
        fi
    done
    "$@" &
    queued_browser_pids+=("$!")
}

wait_browser_jobs() {
    local status=0
    local pid
    for pid in "${queued_browser_pids[@]+"${queued_browser_pids[@]}"}"; do
        if [[ -n "$pid" ]] && ! wait "$pid"; then
            status=1
        fi
    done
    queued_browser_pids=()
    return "$status"
}

prepare_status_badges_assets() {
    # Load the compiled, scoped production rules, retaining each exported component's scope attributes.
    : >"$validation_tmp/badge-components.css"
    local component
    for component in Shared/TruthStateBadge Shared/ProjectionLifecycleBadge Tenants/Audit/AuditAvailabilityState \
        Tenants/Audit/AuditDataGrid Pages/TenantDetailPage Tenants/TenantDataGrid Users/MyTenantsDataGrid; do
        cat "$project_root/src/Hexalith.Tenants.UI/obj/${build_configuration}/${target_framework}/scopedcss/Components/${component}.razor.rz.scp.css" \
            >>"$validation_tmp/badge-components.css"
    done
    cp -- "$script_dir/status-badges-browser-validation.html" "$validation_tmp/badges.html"
}

queue_status_badge_jobs() {
    local culture colors mutation badge_output
    local color_args=()
    for culture in en fr; do
        for colors in none active; do
            color_args=()
            if [[ "$colors" == active ]]; then color_args+=(--force-high-contrast); fi
            for mutation in none missing-name duplicate-descendant wrong-appearance invisible-icon; do
                badge_output="$validation_tmp/badges-${culture}-${colors}-${mutation}.html"
                queue_browser_job dump_dom "status badges ${culture} ${colors} ${mutation}" "$badge_output" \
                    --user-data-dir="$validation_tmp/badge-profile-${culture}-${colors}-${mutation}" \
                    "${color_args[@]}" "${validation_url%/*}/badges.html?culture=${culture}&forcedColors=${colors}&mutation=${mutation}"
            done
        done
    done
}

verify_status_badge_outputs() {
    local culture colors mutation badge_output expected_failure
    for culture in en fr; do
        for colors in none active; do
            for mutation in none missing-name duplicate-descendant wrong-appearance invisible-icon; do
                badge_output="$validation_tmp/badges-${culture}-${colors}-${mutation}.html"
                if [[ "$mutation" == none ]]; then
                    if ! grep -q 'data-validation-status="passed"' "$badge_output" \
                        || ! grep -q 'data-badge-accessibility="passed"' "$badge_output"; then
                        echo "Status badge browser contract failed (${culture}, ${colors})." >&2
                        cat "$badge_output" >&2
                        exit 1
                    fi
                else
                    case "$mutation" in
                        missing-name) expected_failure='Badge accessible name differs from expected localized state' ;;
                        duplicate-descendant) expected_failure='Badge icon/text produces duplicate accessible children' ;;
                        wrong-appearance) expected_failure='Badge emphasis drift' ;;
                        invisible-icon) expected_failure='Badge icon is not visible' ;;
                    esac
                    if ! grep -q 'data-validation-status="failed"' "$badge_output" \
                        || ! validation_report_contains "$badge_output" "$expected_failure"; then
                        echo "Status badge ${mutation} control did not reject for its intended reason (${culture}, ${colors})." >&2
                        cat "$badge_output" >&2
                        exit 1
                    fi
                fi
            done
        done
    done
    printf '%s\n' 'Status badges EN/FR, normal/forced colors: 34 explicit site/state fixtures, localized names, visible icons/text, production styles and computed accessibility/live-region properties passed; 16 targeted mutations rejected. Human spoken output is not qualified.'
}

# Actual component badges qualify localized names and live-region properties in Chromium.
run_status_badges() {
    local test_executable="$project_root/tests/Hexalith.Tenants.UI.Tests/bin/${build_configuration}/${target_framework}/Hexalith.Tenants.UI.Tests"
    if ! TENANTS_BADGE_FIXTURE_DIRECTORY="$validation_tmp" "$test_executable" \
        -method '*StatusBadgeContractTests.StatusBadgesExposeOneLocalizedNameAndExportBrowserFixtures' \
        -method '*TenantDetailSurfaceTests.DetailStatusUsesTheSharedBadgeAnatomy' \
        >"$validation_tmp/badge-fixture-tests.log" 2>&1; then
        echo "Status badge fixture export failed." >&2
        cat "$validation_tmp/badge-fixture-tests.log" >&2
        exit 1
    fi
    prepare_status_badges_assets
    queue_status_badge_jobs
    wait_browser_jobs
    verify_status_badge_outputs
}

if [[ "${1:-}" == --badges-only ]]; then
    run_status_badges
    exit 0
fi

positive_output="$validation_tmp/shipped.html"
run_browser "tenantsFocus.js" "profile-shipped" "$positive_output"
if ! grep -q 'data-validation-status="passed"' "$positive_output"; then
    echo "Shipped focus module failed real-Chromium validation:" >&2
    grep -o '<output id="validation-report">[^<]*' "$positive_output" >&2 || true
    sed -n '1,120p' "${positive_output}.stderr" >&2
    exit 1
fi

# Export fixtures after the initial readiness/browser controls so their bounds exclude unrelated exports.
# Export all real EN/FR component fixtures in one test-host invocation built for $build_configuration
# (Debug/source-reference locally; Story Guards sets TENANTS_BROWSER_BUILD_CONFIGURATION=Release).
start_test_executable="$project_root/tests/Hexalith.Tenants.UI.Tests/bin/${build_configuration}/${target_framework}/Hexalith.Tenants.UI.Tests"
if ! TENANTS_IDENTITY_FIXTURE_DIRECTORY="$validation_tmp" \
    TENANTS_BADGE_FIXTURE_DIRECTORY="$validation_tmp" \
    TENANTS_CORRECTION_FIXTURE_DIRECTORY="$validation_tmp" \
    TENANTS_REMOVE_FOCUS_FIXTURE_DIRECTORY="$validation_tmp" \
    TENANTS_GRANT_FOCUS_FIXTURE_DIRECTORY="$validation_tmp" \
    TENANTS_LIVE_ADMISSION_FIXTURE_DIRECTORY="$validation_tmp" \
    TENANTS_COMMAND_FORM_FIXTURE_DIRECTORY="$validation_tmp" \
    "$start_test_executable" \
    -method 'Hexalith.Tenants.UI.Tests.Components.TenantDomIdentityRenderingTests.*' \
    -method '*StatusBadgeContractTests.StatusBadgesExposeOneLocalizedNameAndExportBrowserFixtures' \
    -method '*TenantDetailSurfaceTests.DetailStatusUsesTheSharedBadgeAnatomy' \
    -method '*TenantCorrectionStartPanelTests.StartAndHandoffPreserveSafeEvidenceWithoutCommandsOrStatusLookups' \
    -method '*CorrectionStartPanelTests.Preview_exports_localized_rendered_markup_for_browser_validation' \
    -method '*GlobalAdministratorCorrectionPanelTests.Global_preview_exports_localized_rendered_markup_for_browser_validation' \
    -method '*AuditEvidenceReceiptTests.Paired_receipt_exports_localized_rendered_markup_for_browser_validation' \
    -method '*GlobalAdministratorsPageTests.RemoveCancelExportsActualFluentControlForBrowserFocus' \
    -method '*GlobalAdministratorsPageTests.GrantCancelExportsActualFluentControlForBrowserFocus' \
    -method '*RemoveTenantMemberFlowTests.LiveRemovalExportsLocalizedMeasuredViewportFixtures' \
    -method '*CommandFormExportsLocalizedBrowserMarkup' \
    -method '*MemberDismissalFocusUsesCurrentInteractiveLauncherOrHeading' \
    >"$validation_tmp/all-fixture-tests.log" 2>&1; then
    echo "Browser validation fixture export failed." >&2
    cat "$validation_tmp/all-fixture-tests.log" >&2
    exit 1
fi
for identity_surface in tenant tenants-my tenants-user; do
    for identity_suffix in '' '-exotic'; do
        if [[ ! -f "$validation_tmp/${identity_surface}${identity_suffix}.html" ]]; then
            echo "Tenant identity fixture export is incomplete." >&2
            exit 1
        fi
    done
done
for identity_fixture in my-detail-standalone my-detail-workspace tenant-detail-return; do
    if [[ ! -f "$validation_tmp/${identity_fixture}.html" ]]; then
        echo "Actual identity navigation fixture export is incomplete." >&2
        exit 1
    fi
done
cp -- "$script_dir/tenant-identity-browser-validation.html" "$validation_tmp/identity.html"
cp -- "$project_root/src/Hexalith.Tenants.UI/obj/${build_configuration}/${target_framework}/scopedcss/Components/Tenants/TenantDataGrid.razor.rz.scp.css" "$validation_tmp/tenant-grid.css"
cp -- "$project_root/src/Hexalith.Tenants.UI/obj/${build_configuration}/${target_framework}/scopedcss/Components/Users/MyTenantsDataGrid.razor.rz.scp.css" "$validation_tmp/membership-grid.css"
start_css_path="$project_root/src/Hexalith.Tenants.UI/obj/${build_configuration}/${target_framework}/scopedcss/Components/Tenants/Audit/TenantCorrectionStartPanel.razor.rz.scp.css"
preview_css_path="$project_root/src/Hexalith.Tenants.UI/obj/${build_configuration}/${target_framework}/scopedcss/Components/Tenants/Audit/CorrectionStartPanel.razor.rz.scp.css"
prepare_status_badges_assets
for fixture in tenant-correction-start-en.html tenant-correction-start-fr.html; do
    if [[ ! -f "$validation_tmp/$fixture" ]]; then
        echo "Correction start fixture export did not create $fixture." >&2
        cat "$validation_tmp/all-fixture-tests.log" >&2
        exit 1
    fi
done
cp -- "$script_dir/tenant-correction-start-browser-validation.html" "$validation_tmp/start.html"
cp -- "$start_css_path" "$validation_tmp/tenant-correction-start.css"
for fixture in tenant-correction-preview-en.html tenant-correction-preview-fr.html tenant-correction-preview-recovery-en.html tenant-correction-preview-recovery-fr.html; do
    if [[ ! -f "$validation_tmp/$fixture" ]]; then
        echo "Correction preview fixture export did not create $fixture." >&2
        cat "$validation_tmp/all-fixture-tests.log" >&2
        exit 1
    fi
done
cp -- "$script_dir/tenant-correction-preview-browser-validation.html" "$validation_tmp/preview.html"
cp -- "$preview_css_path" "$validation_tmp/tenant-correction-preview.css"
for culture in en fr; do
    for viewport in desktop narrow; do
        if [[ ! -f "$validation_tmp/global-correction-preview-${viewport}-${culture}.html" ]]; then
            echo "Global correction preview fixture export is incomplete." >&2
            exit 1
        fi
    done
    if [[ ! -f "$validation_tmp/global-correction-receipt-${culture}.html" ]]; then
        echo "Global paired receipt fixture export is incomplete." >&2
        exit 1
    fi
done
cp -- "$script_dir/global-correction-browser-validation.html" "$validation_tmp/global-correction.html"

# Qualify Cancel using the actual GlobalAdministratorsPage FluentButton output.
for culture in en fr; do
    if [[ ! -s "$validation_tmp/remove-cancel-${culture}.html" ]]; then
        echo "Actual remove Cancel fixture export is incomplete." >&2
        exit 1
    fi
done
cp -- "$script_dir/global-administrator-remove-focus-browser-validation.html" "$validation_tmp/remove-cancel.html"
printf '%s\n' 'export function focusElementById(id) { document.getElementById(id)?.focus(); return false; }' > "$validation_tmp/tenantsFocus-return-false.js"

printf '%s\n' 'let calls = 0; export function focusElementById(id) { const target = document.getElementById(id); target?.focus(); return ++calls === 1 && document.activeElement === target; }' > "$validation_tmp/tenantsFocus-sentinel-false.js"
python3 - "$validation_tmp/remove-cancel.html" "$validation_tmp/remove-cancel-no-fallback.html" <<'PYMUTATION'
from pathlib import Path
import sys
source = Path(sys.argv[1]).read_text(encoding="utf-8")
required = "                    acknowledgement.focus();"
if source.count(required) != 1:
    raise SystemExit("Could not isolate the actual Cancel fallback for mutation validation.")
Path(sys.argv[2]).write_text(source.replace(required, "                    // Mutation: omit required fallback focus."), encoding="utf-8")
PYMUTATION
printf '%s\n' 'Actual remove Cancel browser input SHA-256:'
sha256sum "$validation_tmp/remove-cancel-en.html" "$validation_tmp/remove-cancel-fr.html" \
    "$validation_tmp/global-admins.css" "$(dirname -- "$start_test_executable")/Hexalith.Tenants.UI.dll"


# Export the migrated grant Cancel through the actual page and Fluent component.
for culture in en fr; do
    [[ -s "$validation_tmp/grant-cancel-${culture}.html" ]] || exit 1
done
cp -- "$script_dir/global-administrator-grant-focus-browser-validation.html" "$validation_tmp/grant-cancel.html"
printf '%s\n' 'Actual grant Cancel browser input SHA-256:'
sha256sum "$validation_tmp/grant-cancel-en.html" "$validation_tmp/grant-cancel-fr.html" \
    "$validation_tmp/grant-cancel.html" "$validation_tmp/global-admins.css" \
    "$fluent_module_path" "$fluent_css_path" "$(dirname -- "$start_test_executable")/Hexalith.Tenants.UI.dll"


# B7 uses actual localized removal markup plus the shipped FrontComposer measurement module.
for culture in en fr; do
    for state in unknown safe resized; do
        if [[ ! -f "$validation_tmp/tenant-live-removal-${state}-${culture}.html" ]]; then
            echo "Live admission fixture export is incomplete." >&2
            exit 1
        fi
    done
done
cp -- "$script_dir/tenant-live-admission-browser-validation.html" "$validation_tmp/tenant-live-admission-browser-validation.html"
cp -- "$project_root/src/Hexalith.Tenants.UI/obj/${build_configuration}/${target_framework}/scopedcss/Components/Tenants/Members/RemoveTenantMemberFlow.razor.rz.scp.css" "$validation_tmp/tenant-remove-member.css"
# Qualify the existing responsive forms with production-rendered localized markup.
for culture in en fr; do
    for kind in set remove lifecycle; do
        [[ -s "$validation_tmp/command-form-${kind}-${culture}.html" ]] || exit 1
    done
done
for state in unchanged removed denied; do
    [[ -s "$validation_tmp/member-focus-${state}.html" ]] || exit 1
done
for item in 'Configuration/SetTenantConfigurationFlow:set' 'Configuration/RemoveTenantConfigurationFlow:remove' 'Lifecycle/TenantLifecycleCommandFlow:lifecycle'; do
    cp -- "$project_root/src/Hexalith.Tenants.UI/obj/${build_configuration}/${target_framework}/scopedcss/Components/Tenants/${item%:*}.razor.rz.scp.css" "$validation_tmp/command-form-${item#*:}.css"
done
cp -- "$script_dir/command-form-browser-validation.html" "$validation_tmp/command-form-browser-validation.html"

# Resolve the asset actually selected by this UI build, in source or package mode.
python3 - "$project_root/src/Hexalith.Tenants.UI/obj/${build_configuration}/${target_framework}/staticwebassets.build.json" "$validation_tmp/fc-layout-breakpoints.js" "$validation_tmp/viewport-asset-provenance.json" "$build_configuration" "$validation_tmp/fc-focus.js" <<'PY'
from pathlib import Path
import hashlib
import json
import sys
manifest_path = Path(sys.argv[1])
manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
assets = [asset for asset in manifest.get("Assets", [])
          if asset.get("SourceId") == "Hexalith.FrontComposer.Shell"
          and asset.get("AssetRole") == "Primary"
          and str(asset.get("RelativePath", "")).startswith("js/fc-layout-breakpoints")]
if len(assets) != 1:
    raise SystemExit("The selected UI build must contain exactly one primary FrontComposer breakpoint asset.")
asset = assets[0]
identity = Path(asset["Identity"])
if not identity.is_file():
    raise SystemExit(f"The selected breakpoint asset is unavailable: {identity}")
content = identity.read_bytes()
Path(sys.argv[2]).write_bytes(content)
provenance = {
    "BuildConfiguration": sys.argv[4],
    "Manifest": str(manifest_path),
    "ManifestSha256": hashlib.sha256(manifest_path.read_bytes()).hexdigest(),
    "SourceId": asset["SourceId"],
    "SourceType": asset.get("SourceType"),
    "Identity": str(identity),
    "RelativePath": asset.get("RelativePath"),
    "Integrity": asset.get("Integrity"),
    "Sha256": hashlib.sha256(content).hexdigest(),
}
Path(sys.argv[3]).write_text(json.dumps(provenance, indent=2) + "\n", encoding="utf-8")
print("Breakpoint asset provenance: " + json.dumps(provenance, separators=(",", ":")))
focus_assets = [asset for asset in manifest.get("Assets", [])
                if asset.get("SourceId") == "Hexalith.FrontComposer.Shell"
                and asset.get("AssetRole") == "Primary"
                and str(asset.get("RelativePath", "")).startswith("js/fc-focus")]
if len(focus_assets) != 1:
    raise SystemExit("The selected UI build must contain exactly one primary FrontComposer focus asset.")
focus_identity = Path(focus_assets[0]["Identity"])
focus_content = focus_identity.read_bytes()
Path(sys.argv[5]).write_bytes(focus_content)
print("Focus asset provenance: " + json.dumps({"Identity": str(focus_identity),
      "Sha256": hashlib.sha256(focus_content).hexdigest()}, separators=(",", ":")))
PY
python3 - "$validation_tmp/fc-layout-breakpoints.js" "$validation_tmp/fc-layout-breakpoints-stuck.js" <<'PY'
from pathlib import Path
import sys
source = Path(sys.argv[1]).read_text(encoding="utf-8")
callback = "dotnetRef.invokeMethodAsync('OnViewportTierChangedAsync', tier).catch(() => {});"
if source.count(callback) != 1:
    raise SystemExit("Could not isolate the shipped viewport change callback for mutation validation.")
Path(sys.argv[2]).write_text(source.replace(callback, "// Mutation: suppress subsequent browser measurements."), encoding="utf-8")
PY

# Reject untrusted fixture query parameters before fetching any external or non-allowlisted local asset.
printf '%s\n' 'export function focusElementById() { return true; }' >"$validation_tmp/untrusted-fixture.js"
printf '%s\n' 'body { outline: 1px solid red; }' >"$validation_tmp/untrusted-fixture.css"
printf '%s\n' 'body { outline: 1px solid red; }' >"$validation_tmp/untrusted-availability.css"

# Queue every independent Chromium scenario across bounded parallel workers, then verify every output deterministically.
queue_status_badge_jobs

for culture in en fr; do
    for width in 500 1024; do
        remove_focus_output="$validation_tmp/remove-cancel-${culture}-${width}.output"
        queue_browser_job dump_dom "actual remove Cancel ${culture}/${width}" "$remove_focus_output" \
            --window-size="${width},800" --user-data-dir="$validation_tmp/profile-remove-cancel-${culture}-${width}" \
            "http://127.0.0.1:${validation_port}/remove-cancel.html?culture=${culture}&width=${width}"
    done
done
for culture in en fr; do
    for width in 768 1024; do
        grant_focus_output="$validation_tmp/grant-cancel-${culture}-${width}.output"
        queue_browser_job dump_dom "actual grant Cancel ${culture}/${width}" "$grant_focus_output" \
            --window-size="${width},800" --user-data-dir="$validation_tmp/profile-grant-cancel-${culture}-${width}" \
            "http://127.0.0.1:${validation_port}/grant-cancel.html?culture=${culture}&width=${width}"
    done
done
for grant_control in suppress-focus transparent; do
    grant_control_output="$validation_tmp/grant-control-${grant_control}.output"
    queue_browser_job dump_dom "grant Cancel ${grant_control} control" "$grant_control_output" \
        --window-size=1024,800 --user-data-dir="$validation_tmp/profile-grant-control-${grant_control}" \
        "http://127.0.0.1:${validation_port}/grant-cancel.html?mutation=${grant_control}"
done
for result in true false; do
    remove_focus_mutation="$validation_tmp/remove-cancel-return-${result}.output"
    queue_browser_job dump_dom "actual remove Cancel return-${result} control" "$remove_focus_mutation" \
        --window-size=1024,800 --user-data-dir="$validation_tmp/profile-remove-cancel-return-${result}" \
        "http://127.0.0.1:${validation_port}/remove-cancel.html?module=./tenantsFocus-return-${result}.js"
done
for control in sentinel-false no-fallback; do
    control_module=tenantsFocus.js
    control_page=remove-cancel.html
    if [[ "$control" == sentinel-false ]]; then
        control_module=tenantsFocus-sentinel-false.js
    else
        control_page=remove-cancel-no-fallback.html
    fi
    control_output="$validation_tmp/remove-cancel-${control}.output"
    queue_browser_job dump_dom "actual remove Cancel ${control} control" "$control_output" \
        --window-size=1024,800 --user-data-dir="$validation_tmp/profile-remove-cancel-${control}" \
        "http://127.0.0.1:${validation_port}/${control_page}?module=./${control_module}"
done

identity_output="$validation_tmp/identity.html.output"
queue_browser_job dump_dom "rendered tenant identity" "$identity_output" \
    --window-size=1024,800 --user-data-dir="$validation_tmp/profile-identity" \
    --virtual-time-budget=3000 --dump-dom "http://127.0.0.1:${validation_port}/identity.html"
identity_mutation_output="$validation_tmp/identity-wrong-row.html"
queue_browser_job dump_dom "tenant identity wrong row control" "$identity_mutation_output" \
    --window-size=1024,800 --user-data-dir="$validation_tmp/profile-identity-wrong-row" \
    --virtual-time-budget=3000 --dump-dom "http://127.0.0.1:${validation_port}/identity.html?mutation=wrong-row"

desktop_output="$validation_tmp/shipped-desktop.html"
queue_browser_job run_browser "tenantsFocus.js" "profile-shipped-desktop" "$desktop_output" "global-admins.css" 1024 desktop
forced_colors_output="$validation_tmp/shipped-forced-colors.html"
queue_browser_job run_browser "tenantsFocus.js" "profile-shipped-forced-colors" "$forced_colors_output" "global-admins.css" 390 narrow "availability.css" active
mutation_output="$validation_tmp/return-true.html"
queue_browser_job run_browser "tenantsFocus-return-true.js" "profile-mutation" "$mutation_output"
for style_mutation in inflow hidden; do
    style_output="$validation_tmp/style-${style_mutation}.html"
    queue_browser_job run_browser "tenantsFocus.js" "profile-style-${style_mutation}" "$style_output" "global-admins-${style_mutation}.css"
done
availability_mutation_output="$validation_tmp/availability-unstacked.html"
queue_browser_job run_browser "tenantsFocus.js" "profile-availability-unstacked" "$availability_mutation_output" "global-admins.css" 390 narrow "availability-unstacked.css"

for culture in en fr; do
    for scenario in desktop narrow forced-colors; do
        start_width=1024
        start_color_args=()
        start_colors=none
        if [[ "$scenario" != desktop ]]; then start_width=390; fi
        if [[ "$scenario" == forced-colors ]]; then start_color_args+=(--force-high-contrast); start_colors=active; fi
        start_output="$validation_tmp/start-${culture}-${scenario}.html"
        queue_browser_job dump_dom "correction start ${culture}/${scenario}" "$start_output" \
            "${start_color_args[@]}" --window-size="${start_width},800" --user-data-dir="$validation_tmp/profile-start-${culture}-${scenario}" \
            --virtual-time-budget=3000 --dump-dom \
            "http://127.0.0.1:${validation_port}/start.html?culture=${culture}&forcedColors=${start_colors}"
        preview_output="$validation_tmp/preview-${culture}-${scenario}.html"
        queue_browser_job dump_dom "correction preview ${culture}/${scenario}" "$preview_output" \
            "${start_color_args[@]}" --window-size="${start_width},800" --user-data-dir="$validation_tmp/profile-preview-${culture}-${scenario}" \
            --virtual-time-budget=3000 --dump-dom \
            "http://127.0.0.1:${validation_port}/preview.html?culture=${culture}&forcedColors=${start_colors}"
        global_output="$validation_tmp/global-${culture}-${scenario}.html"
        queue_browser_job dump_dom "global correction ${culture}/${scenario}" "$global_output" \
            "${start_color_args[@]}" --window-size="${start_width},800" --user-data-dir="$validation_tmp/profile-global-${culture}-${scenario}" \
            --virtual-time-budget=3000 --dump-dom \
            "http://127.0.0.1:${validation_port}/global-correction.html?culture=${culture}&viewport=$([[ "$scenario" == desktop ]] && echo desktop || echo narrow)&forcedColors=${start_colors}"
    done
done
recovery_mutation_output="$validation_tmp/recovery-no-tabindex.html"
queue_browser_job dump_dom "recovery missing tabindex mutation" "$recovery_mutation_output" \
    --window-size=1024,800 --user-data-dir="$validation_tmp/profile-recovery-no-tabindex" \
    --virtual-time-budget=3000 --dump-dom \
    "http://127.0.0.1:${validation_port}/preview.html?culture=en&missingRecoveryTabindex=true"

for culture in en fr; do
    live_output="$validation_tmp/live-admission-${culture}.html"
    queue_browser_job dump_dom "live admission ${culture}" "$live_output" \
        --run-all-compositor-stages-before-draw --window-size=1366,1000 --user-data-dir="$validation_tmp/profile-live-admission-${culture}" \
        --virtual-time-budget=3000 --dump-dom \
        "http://127.0.0.1:${validation_port}/tenant-live-admission-browser-validation.html?culture=${culture}"
done
live_mutation_output="$validation_tmp/live-admission-stuck-measurement.html"
queue_browser_job dump_dom "live admission stuck measurement control" "$live_mutation_output" \
    --run-all-compositor-stages-before-draw --window-size=1366,1000 --user-data-dir="$validation_tmp/profile-live-admission-mutation" \
    --virtual-time-budget=3000 --dump-dom \
    "http://127.0.0.1:${validation_port}/tenant-live-admission-browser-validation.html?culture=en&mutation=true"

for culture in en fr; do
    form_output="$validation_tmp/command-forms-${culture}.html"
    queue_browser_job dump_dom "responsive command forms ${culture}" "$form_output" \
        --window-size=1366,1000 --user-data-dir="$validation_tmp/profile-command-forms-${culture}" \
        "http://127.0.0.1:${validation_port}/command-form-browser-validation.html?culture=${culture}"
done
for mutation in unscoped no-modal; do
    form_output="$validation_tmp/command-forms-${mutation}.html"
    queue_browser_job dump_dom "responsive command forms ${mutation} control" "$form_output" \
        --window-size=1366,1000 --user-data-dir="$validation_tmp/profile-command-forms-${mutation}" \
        "http://127.0.0.1:${validation_port}/command-form-browser-validation.html?culture=en&mutation=${mutation}"
done

for invalid_spec in \
    "module|https://evil.example/untrusted.js|Unsupported module fixture asset" \
    "module|./untrusted-fixture.js|Unsupported module fixture asset" \
    "css|./untrusted-fixture.css|Unsupported css fixture asset" \
    "availabilityCss|./untrusted-availability.css|Unsupported availabilityCss fixture asset"; do
    IFS='|' read -r invalid_param invalid_value expected_invalid_error <<<"$invalid_spec"
    invalid_slug="${invalid_param}-$(printf '%s' "$invalid_value" | tr -c 'A-Za-z0-9' '_')"
    invalid_output="$validation_tmp/invalid-asset-${invalid_slug}.html"
    queue_browser_job dump_dom "untrusted ${invalid_param} fixture control" "$invalid_output" \
        --window-size=390,800 --user-data-dir="$validation_tmp/profile-invalid-${invalid_slug}" \
        --virtual-time-budget=3000 --dump-dom \
        "${validation_url}?${invalid_param}=${invalid_value}"
done

status_filter_output="$validation_tmp/status-filter-label.out"
run_status_filter_label() {
    node tests/Hexalith.Tenants.UI.Tests/Browser/validate-status-filter-label-browser.mjs \
        "$build_configuration" "$dump_browser_path" "$browser_timeout_seconds" \
        >"$status_filter_output"
}
queue_browser_job run_status_filter_label
queue_browser_job run_chromium "browser version" "$validation_tmp/browser-version.txt" "$browser_path" --version

wait_browser_jobs

verify_status_badge_outputs

for culture in en fr; do
    for width in 500 1024; do
        remove_focus_output="$validation_tmp/remove-cancel-${culture}-${width}.output"
        if ! grep -q 'data-validation-status="passed"' "$remove_focus_output"; then
            echo "Actual remove Cancel focus ${culture}/${width} failed:" >&2
            grep -o '<output id="validation-report">[^<]*' "$remove_focus_output" >&2 || true
            exit 1
        fi
        grep -o '<output id="validation-report">[^<]*' "$remove_focus_output"
    done
done
for culture in en fr; do
    for width in 768 1024; do
        grant_focus_output="$validation_tmp/grant-cancel-${culture}-${width}.output"
        if ! grep -q 'data-validation-status="passed"' "$grant_focus_output"; then
            grep -o '<output id="validation-report">[^<]*' "$grant_focus_output" >&2 || true
            exit 1
        fi
        grep -o '<output id="validation-report">[^<]*' "$grant_focus_output"
    done
done
for grant_control in suppress-focus transparent; do
    grant_control_output="$validation_tmp/grant-control-${grant_control}.output"
    if ! grep -q 'data-validation-status="failed"' "$grant_control_output" \
        || ! validation_report_contains "$grant_control_output" 'Actual grant Cancel host did not receive visible focus'; then
        echo "Grant Cancel ${grant_control} control was not rejected by its focus assertion." >&2
        exit 1
    fi
done
printf '%s\n' 'Actual grant Cancel: omitted focus forwarding and transparent-control mutations correctly rejected.'
for result in true false; do
    remove_focus_mutation="$validation_tmp/remove-cancel-return-${result}.output"
    if ! grep -q 'data-validation-status="failed"' "$remove_focus_mutation"; then
        echo "Actual remove Cancel validator accepted the return-${result} control or did not complete." >&2
        exit 1
    fi
    validation_report_contains "$remove_focus_mutation" 'Actual Cancel host focus was not reported successful' || {
        echo "The return-${result} control did not fail the expected focus check." >&2
        exit 1
    }
done
for control in sentinel-false no-fallback; do
    expected_failure='Successful Cancel focus incorrectly entered acknowledgement fallback'
    if [[ "$control" != sentinel-false ]]; then
        expected_failure='Unavailable Cancel disabled did not report failure and preserve fallback'
    fi
    control_output="$validation_tmp/remove-cancel-${control}.output"
    if ! grep -q 'data-validation-status="failed"' "$control_output" \
        || ! validation_report_contains "$control_output" "$expected_failure"; then
        echo "Actual remove Cancel ${control} control did not fail its specific assertion." >&2
        exit 1
    fi
done
printf '%s\n' "Actual Blazor remove Cancel EN/FR: document/shadow focus and unavailable-target fallback passed at measured 500/1024px; direct-result, sentinel-result and missing-fallback controls rejected."

if ! grep -q 'data-validation-status="passed"' "$identity_output"; then
    echo "Rendered tenant identity navigation/focus failed:" >&2
    grep -o '<output id="validation-report">[^<]*' "$identity_output" >&2 || true
    exit 1
fi
grep -o '<output id="validation-report">[^<]*' "$identity_output"
if ! grep -q 'data-validation-status="failed"' "$identity_mutation_output" \
    || ! validation_report_contains "$identity_mutation_output" 'Focus did not return to the correct row launcher'; then
    echo "Tenant identity validator did not reject focus on another row." >&2
    exit 1
fi
printf '%s\n' "Rendered tenant identity wrong-row focus control: correctly rejected."

if ! grep -q 'data-validation-status="passed"' "$desktop_output"; then
    echo "Shipped desktop receipt header failed real-Chromium validation:" >&2
    grep -o '<output id="validation-report">[^<]*' "$desktop_output" >&2 || true
    sed -n '1,120p' "${desktop_output}.stderr" >&2
    exit 1
fi

if ! grep -q 'data-validation-status="passed"' "$forced_colors_output" \
    || ! validation_report_contains "$forced_colors_output" 'availability-forced-colors-active-visible-text-icon-focus-outline'; then
    echo "Shipped audit availability failed real-Chromium forced-colors validation:" >&2
    grep -o '<output id="validation-report">[^<]*' "$forced_colors_output" >&2 || true
    sed -n '1,120p' "${forced_colors_output}.stderr" >&2
    exit 1
fi

if grep -q 'data-validation-status="passed"' "$mutation_output"; then
    echo "Validator accepted a return-true focusElementById mutation without focus movement." >&2
    exit 1
fi
if ! grep -q 'data-validation-status="failed"' "$mutation_output"; then
    echo "Mutation validation did not complete in Chromium." >&2
    exit 1
fi

for style_mutation in inflow hidden; do
    style_output="$validation_tmp/style-${style_mutation}.html"
    if grep -q 'data-validation-status="passed"' "$style_output"; then
        echo "Validator accepted an overriding ${style_mutation} removal-dialog rule." >&2
        exit 1
    fi
    if ! grep -q 'data-validation-status="failed"' "$style_output" \
        || ! validation_report_contains "$style_output" 'FAIL remove-dialog-style: visible fixed foreground bounds required'; then
        echo "The ${style_mutation} removal-dialog mutation did not fail the computed-style check." >&2
        exit 1
    fi
done

if grep -q 'data-validation-status="passed"' "$availability_mutation_output"; then
    echo "Validator accepted availability recoveries that no longer stack at 390px." >&2
    exit 1
fi
if ! grep -q 'data-validation-status="failed"' "$availability_mutation_output" \
    || ! validation_report_contains "$availability_mutation_output" 'FAIL availability-style: narrow recoveries did not stack full-width'; then
    echo "The unstacked availability mutation did not fail the computed-layout check." >&2
    exit 1
fi

for culture in en fr; do
    for scenario in desktop narrow forced-colors; do
        start_output="$validation_tmp/start-${culture}-${scenario}.html"
        if ! grep -q 'data-validation-status="passed"' "$start_output"; then
            echo "Rendered correction start ${culture}/${scenario} failed:" >&2
            grep -o '<output id="validation-report">[^<]*' "$start_output" >&2 || true
            exit 1
        fi
        preview_output="$validation_tmp/preview-${culture}-${scenario}.html"
        if ! grep -q 'data-validation-status="passed"' "$preview_output"; then
            echo "Rendered correction preview ${culture}/${scenario} failed:" >&2
            grep -o '<output id="validation-report">[^<]*' "$preview_output" >&2 || true
            exit 1
        fi
        global_output="$validation_tmp/global-${culture}-${scenario}.html"
        if ! grep -q 'data-validation-status="passed"' "$global_output"; then
            echo "Rendered global correction ${culture}/${scenario} failed:" >&2
            grep -o '<output id="validation-report">[^<]*' "$global_output" >&2 || true
            exit 1
        fi
    done
done
if ! grep -q 'data-validation-status="failed"' "$recovery_mutation_output" \
    || ! validation_report_contains "$recovery_mutation_output" 'FAIL Recovery reason is not programmatically focusable'; then
    echo "The missing recovery tabindex mutation did not fail the DOM focus check." >&2
    exit 1
fi
printf '%s\n' "Rendered tenant start/preview/recovery EN/FR: desktop, narrow, forced colors and recovery-reason DOM focus passed; missing-tabindex control rejected. Static cancel/Escape focus helpers and zero fixture browser egress passed."
printf '%s\n' "Rendered global correction preview and paired receipt EN/FR: desktop, narrow read-only, forced colors, safety facts and focus passed."

for culture in en fr; do
    live_output="$validation_tmp/live-admission-${culture}.html"
    if ! grep -q 'data-validation-status="passed"' "$live_output"; then
        echo "Rendered live removal admission ${culture} failed:" >&2
        grep -o '<output id="validation-report">[^<]*' "$live_output" >&2 || true
        exit 1
    fi
done
if ! grep -q 'data-validation-status="failed"' "$live_mutation_output" \
    || ! validation_report_contains "$live_mutation_output" 'Measured viewport did not emit tier 0'; then
    echo "The stuck viewport measurement mutation was not rejected." >&2
    grep -o '<output id="validation-report">[^<]*' "$live_mutation_output" >&2 || true
    exit 1
fi
printf '%s\n' "Rendered live removal EN/FR: measured 1024/767/768 viewport transitions, Unknown/Safe/resized refusal markup, retained lifecycle/audit, cancel focus and observer disposal passed; stuck measurement control rejected."

for culture in en fr; do
    form_output="$validation_tmp/command-forms-${culture}.html"
    if ! grep -q 'data-validation-status="passed"' "$form_output"; then
        grep -o '<output id="validation-report">[^<]*' "$form_output" >&2 || true
        exit 1
    fi
done
for mutation in unscoped no-modal; do
    form_output="$validation_tmp/command-forms-${mutation}.html"
    if ! grep -q 'data-validation-status="failed"' "$form_output"; then
        echo "Responsive form ${mutation} control did not reject." >&2
        exit 1
    fi
    if [[ "$mutation" == unscoped ]]; then
        validation_report_contains "$form_output" 'set form layout at 390' || exit 1
    else
        validation_report_contains "$form_output" 'Native modal containment at 767' || exit 1
    fi
done
printf '%s\n' "Rendered command forms EN/FR: compiled form/label layout at 390/767/768/1024/1366, configuration warning visibility, actual member Cancel/native modal, native Shift-Tab/Enter and launcher/heading focus passed; missing scope/native-modal controls rejected."

for invalid_spec in \
    "module|https://evil.example/untrusted.js|Unsupported module fixture asset" \
    "module|./untrusted-fixture.js|Unsupported module fixture asset" \
    "css|./untrusted-fixture.css|Unsupported css fixture asset" \
    "availabilityCss|./untrusted-availability.css|Unsupported availabilityCss fixture asset"; do
    IFS='|' read -r invalid_param invalid_value expected_invalid_error <<<"$invalid_spec"
    invalid_slug="${invalid_param}-$(printf '%s' "$invalid_value" | tr -c 'A-Za-z0-9' '_')"
    invalid_output="$validation_tmp/invalid-asset-${invalid_slug}.html"
    if ! grep -q 'data-validation-status="failed"' "$invalid_output" \
        || ! validation_report_contains "$invalid_output" "$expected_invalid_error"; then
        echo "Focus validator did not reject untrusted ${invalid_param}=${invalid_value}." >&2
        grep -o '<output id="validation-report">[^<]*' "$invalid_output" >&2 || true
        exit 1
    fi
done
if grep -qE '"GET /untrusted-(fixture\.(js|css)|availability\.css) ' "$validation_tmp/server.log"; then
    echo "Focus validator requested an untrusted local fixture asset." >&2
    grep -E '"GET /untrusted-' "$validation_tmp/server.log" >&2 || true
    exit 1
fi
printf '%s\n' "Untrusted fixture asset query parameters (module, css, availabilityCss): correctly rejected without fetching untrusted assets"

browser_version="$(head -n 1 "$validation_tmp/browser-version.txt")"
positive_report="$(grep -o '<output id="validation-report">[^<]*' "$positive_output" | sed 's/.*>//')"
desktop_report="$(grep -o '<output id="validation-report">[^<]*' "$desktop_output" | sed 's/.*>//')"
forced_colors_report="$(grep -o '<output id="validation-report">[^<]*' "$forced_colors_output" | sed 's/.*>//')"
mutation_report="$(grep -o '<output id="validation-report">[^<]*' "$mutation_output" | sed 's/.*>//')"
printf '%s\n' "Browser: $browser_version"
printf '%s\n' "Shipped module: $positive_report"
printf '%s\n' "Shipped desktop: $desktop_report"
printf '%s\n' "Shipped forced colors: $forced_colors_report"
printf '%s\n' "Return-true mutation: correctly rejected ($mutation_report)"
printf '%s\n' "Removal-dialog in-flow and hidden CSS mutations: correctly rejected"
printf '%s\n' "Unstacked availability recoveries at 390px: correctly rejected"

cat "$status_filter_output"
