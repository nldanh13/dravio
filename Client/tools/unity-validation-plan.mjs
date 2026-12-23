// Build a bounded Editor test plan; no Unity, Auth, descriptor or network access.
import assert from 'node:assert/strict';
import {execFileSync} from 'node:child_process';
import {randomUUID} from 'node:crypto';
import {existsSync, mkdirSync, readFileSync, realpathSync, statSync, writeFileSync} from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

export const EDITOR_VERSION = '6000.6.10f1';
export const TEST_FRAMEWORK_VERSION = '1.4.6';

// Diagnostic snapshot of selected checkout files, not a claim about packages
// loaded by the Editor. Unity can update its resolution after this preflight.
function packageVersionEvidence(project, manifest) {
  let locked = null, lockStatus;
  try {
    const data = JSON.parse(readFileSync(path.join(project, 'Packages/packages-lock.json'), 'utf8'));
    if (data?.dependencies && typeof data.dependencies === 'object' && !Array.isArray(data.dependencies)) {
      locked = data.dependencies;
      lockStatus = 'read';
    } else lockStatus = 'invalid';
  } catch (error) {
    lockStatus = error.code === 'ENOENT' ? 'missing' : error instanceof SyntaxError ? 'invalid' : 'unavailable';
  }
  // Package references may be file paths or repository URLs. Record versions
  // only, and never copy registry URLs or unrelated package metadata into logs.
  const version = value => typeof value === 'string' && /^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?(?:\+[0-9A-Za-z.-]+)?$/.test(value) ? value : null;
  const entries = {};
  for (const id of ['com.unity.test-framework', 'com.unity.ugui']) {
    const item = locked?.[id];
    entries[id] = {
      declared: version(manifest.dependencies?.[id]),
      resolved_from_lock: version(item?.version),
      lock_package_source: ['builtin', 'registry', 'git', 'local', 'embedded'].includes(item?.source) ? item.source : null,
    };
  }
  return {
    observed_at: 'preflight_before_unity',
    declared_source: 'Client/Packages/manifest.json',
    resolved_source: 'Client/Packages/packages-lock.json',
    lock_status: lockStatus,
    entries,
  };
}

// Windows PowerShell 5.1 may decode native stdout using its console code page.
// ASCII JSON escapes preserve Unicode paths without changing the user's console.
export const consoleJson = value => JSON.stringify(value).replace(/[^\x00-\x7f]/g,
  char => '\\u' + char.charCodeAt(0).toString(16).padStart(4, '0'));

export function isWithin(root, target, paths = path) {
  const relative = paths.relative(root, target);
  return relative === '' || (relative !== '..' && !relative.startsWith('..' + paths.sep) && !paths.isAbsolute(relative));
}

// Resolve junctions/symlinks even when the final output directory is new.
function canonicalFutureDirectory(input) {
  assert.ok(path.isAbsolute(input), 'OutputRoot must be an absolute path');
  let ancestor = path.resolve(input);
  const suffix = [];
  while (!existsSync(ancestor)) {
    suffix.unshift(path.basename(ancestor));
    const parent = path.dirname(ancestor);
    assert.notEqual(parent, ancestor, 'Cannot resolve output directory');
    ancestor = parent;
  }
  assert.ok(statSync(ancestor).isDirectory(), 'Output ancestor must be a directory');
  return path.join(realpathSync.native(ancestor), ...suffix);
}

export function makePlan(repositoryRoot, outputRoot, {now = new Date(), nonce = randomUUID()} = {}) {
  // Native resolution expands Windows 8.3 names as well as junctions. Use it
  // consistently: Git may report the long name for a short-name TEMP checkout.
  const repo = realpathSync.native(repositoryRoot);
  const git = (...args) => execFileSync('git', ['-C', repo, ...args], {encoding: 'utf8', windowsHide: true}).trim();
  const gitRoot = realpathSync.native(git('rev-parse', '--show-toplevel'));
  assert.equal(path.relative(repo, gitRoot), '', 'Run from the Dravio repository root');
  const project = realpathSync.native(path.join(repo, 'Client'));
  assert.ok(isWithin(repo, project), 'Client must be inside this checkout');
  const version = readFileSync(path.join(project, 'ProjectSettings/ProjectVersion.txt'), 'utf8')
    .match(/^m_EditorVersion:\s*(\S+)\s*$/m)?.[1];
  assert.equal(version, EDITOR_VERSION, 'Review the runner before changing the project Editor version');
  const packages = JSON.parse(readFileSync(path.join(project, 'Packages/manifest.json'), 'utf8'));
  assert.equal(packages.dependencies['com.unity.test-framework'], TEST_FRAMEWORK_VERSION,
    'Review the runner before changing the test framework version');
  const output = canonicalFutureDirectory(outputRoot ?? path.join(path.dirname(repo), path.basename(repo) + '-evidence'));
  assert.ok(!isWithin(repo, output), 'Evidence output must be outside the repository');
  const commit = git('rev-parse', 'HEAD');
  assert.match(commit, /^[0-9a-f]{40}$/);
  assert.match(nonce, /^[a-zA-Z0-9-]+$/);
  assert.ok(Number.isFinite(now.getTime()), 'Invalid run timestamp');
  const run = path.join(output, 'unity-' + now.toISOString().replaceAll(/[:.]/g, '-') + '-' + commit.slice(0, 8) + '-' + nonce);
  const definitions = [
    {id: 'editmode', platform: 'EditMode', assembly: 'Dravio.Tests.EditMode', filter: [], required_case: null, required_cases: []},
    {id: 'startup', platform: 'PlayMode', assembly: 'Dravio.Tests.PlayMode',
      filter: ['-testFilter', 'Dravio.Tests.AuthoritativeStartupSmokeTests'], required_case: 'Dravio.Tests.AuthoritativeStartupSmokeTests.',
      required_cases: [
        'Boot_bootstrap_tutorial_11_steps_then_pve_without_demo',
        'Manual_feed_waits_for_server_read_rejects_duplicate_and_retires_the_old_confirmation',
        'Authoritative_world_reuses_models_at_exact_display_anchors_without_demo_actors',
        'Island_action_refuses_retired_checkpoint_and_wrong_nest_before_transport',
        'Ready_scene_preserves_boot_reward_focus_and_takeover_priority',
        'Failed_bootstrap_remains_blocked_and_cannot_start_tutorial_or_pve',
        'Safe_area_flips_y_and_keeps_asymmetric_cutouts',
        'Safe_area_clamps_fold_resize_and_rejects_transient_invalid_geometry',
      ].map(name => 'Dravio.Tests.AuthoritativeStartupSmokeTests.' + name)},
    {id: 'gameplay', platform: 'PlayMode', assembly: 'Dravio.Tests.PlayMode',
      filter: ['-testCategory', 'Gameplay'], required_case: 'Dravio.Tests.UiShellTests.Confirmed_feed_floats_hearts_over_the_dragon',
      required_cases: [
        ...[
          'Confirmed_feed_floats_hearts_over_the_dragon',
          'Pve_map_defers_rebuild_while_replay_hides_it_and_shows_latest_result_on_return',
          'Pve_map_prep_fight_and_result',
          'Pve_suggestion_previews_then_adds_without_sending_a_battle',
          'Pve_training_returns_to_exact_draft_after_confirmed_skill_upgrade',
          'Rejected_feed_does_not_create_hearts',
          'Reduced_motion_suppresses_and_cancels_feed_hearts',
          'Dialog_pops_in_without_blocking_input',
          'Reduced_motion_dialog_keeps_full_scale_and_interactive_controls',
          'Full_screen_suspends_island_without_losing_synced_models',
          'Leader_create_requires_model_and_name',
          'Hud_uses_semantic_icons_and_preserves_navigation',
        ].map(name => 'Dravio.Tests.UiShellTests.' + name),
        ...[
          'Demo_pair_suggests_eligible_parents_and_rechecks_confirmation',
          'Demo_pair_fast_forward_preserves_selection_and_never_auto_claims',
          'Demo_pair_opens_the_exact_egg_and_reveals_its_family_after_claim',
          'Growth_meals_and_milestones_require_a_current_online_dragon',
          'Growth_training_consumes_one_scroll_and_only_equips_after_review',
          'Growth_family_team_replays_one_result_and_returns_to_the_same_dragon',
          'Campaign_open_hub_resumes_jobs_and_uses_one_island',
          'Campaign_gates_tutorial_account_and_time_skips',
          'Campaign_history_replays_the_selected_battle_without_claiming_or_starting_another',
        ].map(name => 'Dravio.Tests.DemoBreedingTests.' + name),
        ...[
          'Ui_display_camera_covers_an_empty_display_and_ignores_render_texture_cameras',
          'Ui_display_camera_yields_without_mutating_an_existing_display_camera',
          'Ui_display_camera_lifecycle_releases_only_its_owned_camera',
          'Local_blocked_view_has_display_output_before_any_island_exists',
        ].map(name => 'Dravio.Tests.UiDisplayCameraTests.' + name),
        'Dravio.Tests.IslandBuilderMotionTests.Worker_follows_island_coordinates_and_rebinds_without_replaying_the_walk',
        'Dravio.Tests.IslandDragonMotionTests.Playful_dragon_takes_a_break_to_hop_inside_its_own_wander_radius',
        'Dravio.Tests.IslandDragonMotionTests.Rest_hunger_and_play_cannot_start_or_replay_a_feed',
        'Dravio.Tests.UiShellTests.Island_nameplates_are_outline_only_and_status_survives_name_lod',
        'Dravio.Tests.IslandZoomTests.Initial_island_frames_buildings_and_paths_reuse_mesh_until_footprints_change',
        'Dravio.Tests.IslandZoomTests.Overview_reduces_geometry_and_preserves_actor_identity_through_both_zoom_thresholds',
        'Dravio.Tests.IslandZoomTests.Hidden_island_reconciles_new_actors_and_finished_jobs_before_returning_to_overview',
        'Dravio.Tests.IslandZoomTests.Published_garden_shows_only_planned_trees_and_suspends_butterflies_at_distance',
        ...[
          'Canvas_harvest_cards_sort_fullness_and_open_the_selected_producer',
          'Canvas_collect_all_submits_once_and_presents_verified_grants',
          'Canvas_collect_all_rejects_stale_and_withdrawn_capabilities',
          'Canvas_map_harvest_flies_once_on_commit_and_keeps_reduced_motion_receipts',
          'Upgrade_marker_shares_the_producer_without_covering_collect_and_loses_the_bar_on_rebind',
          'Canvas_shared_hud_routes_verified_panels_without_demo_state',
          'Canvas_collect_waits_for_authoritative_read_and_blocks_duplicate_taps',
          'Canvas_build_requires_review_and_sends_exact_signed_placement',
          'Canvas_scenery_toggle_and_placement_keep_the_map_interactive',
          'Canvas_upgrade_prerequisite_navigates_without_submitting',
          'Canvas_quest_guide_rebinds_to_verified_progress_without_spending_or_claiming',
          'Canvas_quest_guide_opens_a_draft_or_farm_and_keeps_earned_only_islands_usable',
          'Canvas_build_cards_show_cost_and_navigate_without_spending',
          'Canvas_build_cards_defer_unknown_construction_to_jobs',
          'Canvas_feed_shortcuts_preview_reserved_food_and_reject_stale_taps',
          'Canvas_reward_grid_preserves_each_grant_and_close_cannot_spend_or_claim',
          'Canvas_meadow_butterflies_follow_motion_and_scenery_visibility',
          'Canvas_layout_preview_rotates_flags_collisions_and_exits_without_sending',
          'Canvas_layout_preview_checks_geometry_even_without_build_budget',
          'Canvas_build_precision_cycles_nearby_slots_and_moves_one_cell_without_spending',
          'Canvas_nearby_dragon_celebrates_verified_harvest_once',
          'Canvas_harvest_respects_new_dragon_needs_and_feed_animation',
          'Canvas_editor_long_text_reaches_hud_jobs_and_battle_result',
          'Canvas_pve_dispatches_once_replays_the_commit_and_returns_to_the_verified_wallet',
          'Canvas_pve_reduced_motion_waits_for_watch_and_refuses_another_battles_replay',
          'Canvas_pve_pending_retry_never_resubmits_and_rejection_returns_to_preparation',
          'Canvas_pve_skipping_a_slow_replay_unlocks_the_next_stage_after_the_read',
          'Canvas_pve_retired_lineup_cannot_dispatch_after_a_fresh_read',
          'Canvas_hatch_from_win_previews_only_the_new_egg_then_resumes_and_feeds_the_newborn',
          'Canvas_hatch_after_skipping_a_slow_replay_waits_for_storage',
          'Canvas_hatch_picks_a_stored_egg_and_rejects_a_retired_start_after_a_new_read',
          'Canvas_hatch_skips_reveal_and_preserves_the_dragon_when_the_active_roster_is_full',
          'Canvas_hatch_never_reveals_a_dragon_for_another_job',
          'Canvas_hatch_expired_binding_requires_explicit_login_before_confirming_takeover',
          'Canvas_hatch_grown_dragon_can_join_its_first_two_member_team',
          'Canvas_pair_selects_and_suggests_without_writes_then_returns_to_care',
          'Canvas_pair_drops_retired_targets_on_refresh_and_back',
          'Canvas_pair_source_opens_the_verified_first_stage_and_fights_once',
          'Canvas_pair_stored_egg_uses_its_own_hatch_preview',
          'Canvas_pair_quest_opens_the_lifetime_card_without_claiming',
          'Canvas_growth_refreshes_a_baby_before_preparing_its_first_fight',
          'Canvas_growth_keeps_existing_positions_and_only_adds_the_selected_dragon',
          'Canvas_growth_rejects_stale_profile_taps_and_requires_a_slot_when_full',
          'Canvas_courier_collects_one_full_farm_and_waits_for_a_verified_reward',
          'Canvas_courier_map_order_loads_only_after_commit_and_returns_the_same_dragon',
          'Canvas_blocked_courier_offers_direct_collect_without_moving_dragon',
          'Canvas_courier_recalls_and_stale_reads_never_harvest',
          'Canvas_work_preview_returns_home_and_never_assigns_or_spends',
          'Canvas_work_picker_cancels_on_new_read_and_collects_only_after_explicit_tap',
          'Canvas_hungry_dragon_can_open_care_without_starting_a_visit',
          'Canvas_dragon_needs_use_one_nonblocking_caption',
          'Canvas_dragon_reacts_to_a_feed_once_beside_the_profile',
          'Canvas_quest_cards_show_verified_rewards_and_claim_only_the_selected_period',
          'Canvas_upgrade_cancel_and_stale_confirmation_send_nothing',
          'Canvas_quest_claim_preserves_period_and_deduplicates_reward',
          'Canvas_feed_pending_retry_keeps_original_command_and_server_stats',
          'Canvas_modal_and_takeover_raycasts_fence_the_island',
          'Canvas_boot_retry_requires_an_explicit_control',
          'Canvas_vi_en_text_scale_and_touch_targets_stay_usable',
        ].map(name => 'Dravio.Tests.AuthoritativeCanvasTests.' + name),
      ]},
    {id: 'lqa', platform: 'PlayMode', assembly: 'Dravio.Tests.PlayMode',
      filter: ['-testCategory', 'LQA'], required_case: 'Dravio.Tests.UiShellTests.P1_text_overflow_matrix_vi_en_100_to_200',
      required_cases: [
        ...[
          'Island_dragon_badges_keep_visibility_and_components_through_refresh',
          'Ui_teardown_recovers_context_root_before_create_returns',
          'P1_text_overflow_matrix_vi_en_100_to_200',
        ].map(name => 'Dravio.Tests.UiShellTests.' + name),
        ...[
          'Touch_probe_requires_the_minimum_on_each_axis',
          'Text_height_floor_grows_the_row_and_moves_the_next_control',
          'Chrome_reflows_actions_below_a_long_title_and_reserves_body_space',
          'Round_caption_and_badge_keep_the_scaled_text_inside_their_rects',
          'Wrapping_rows_keep_multiline_controls_inside_and_hit_the_expanded_button',
          'Wrapping_row_remeasures_long_then_short_labels_without_height_ratchet',
          'Dragon_list_tabs_reflow_above_search_and_cards_at_large_text',
          'Leader_create_keeps_name_reachable_across_wide_and_narrow_layouts',
        ].map(name => 'Dravio.Tests.ResponsiveTextLayoutTests.' + name),
      ]},
  ];
  const suites = definitions.map(d => ({
    id: d.id, platform: d.platform, assembly: d.assembly, required_case: d.required_case,
    // Additive to the legacy field: every named case must appear exactly once
    // and pass in this assembly. A partial category discovery is not success.
    required_cases: d.required_cases,
    xml: path.join(run, d.id + '.xml'), log: path.join(run, d.id + '.log'),
    arguments: ['-batchmode', '-projectPath', project, '-runTests', '-testPlatform', d.platform,
      '-assemblyNames', d.assembly, ...d.filter, '-testResults', path.join(run, d.id + '.xml'), '-logFile', path.join(run, d.id + '.log')],
  }));
  return {
    format_version: 1, repository: repo, project, output: run, created_utc: now.toISOString(),
    source: {commit, dirty_at_start: git('status', '--porcelain', '--untracked-files=normal').length > 0},
    expected_unity_version: version,
    // Legacy field remains the manifest declaration for existing consumers.
    test_framework_version: packages.dependencies['com.unity.test-framework'],
    test_framework_version_source: 'Client/Packages/manifest.json',
    package_versions: packageVersionEvidence(project, packages),
    scope: {automated: 'Editor EditMode, mock checkpoint startup/Canvas gameplay, demo receipt effects and LQA; not live HTTP',
      manual_http_playtest: 'not_run', windows_dpapi_http: 'not_run', android_device: 'not_run', native_lqa: 'not_run'},
    suites,
  };
}

export function preparePlan(repositoryRoot, outputRoot) {
  const plan = makePlan(repositoryRoot, outputRoot);
  mkdirSync(path.dirname(plan.output), {recursive: true});
  mkdirSync(plan.output); // Never reuse stale XML or overwrite an earlier run.
  writeFileSync(path.join(plan.output, 'plan.json'), JSON.stringify(plan, null, 2) + '\n');
  return plan;
}

// ESM's URL can retain an 8.3 spelling even when argv resolves to its long name.
// Normalize both filesystem paths, including case handling on Windows.
if (process.argv[1] && path.relative(realpathSync.native(fileURLToPath(import.meta.url)),
  realpathSync.native(process.argv[1])) === '') {
  try {
    assert.ok(Number(process.versions.node.split('.')[0]) >= 22, 'Node 22 or newer is required');
    const args = process.argv.slice(2), values = {};
    for (let i = 0; i < args.length; i += 2) {
      assert.ok(['--repository', '--output'].includes(args[i]) && args[i + 1] && !values[args[i]], 'Expected --repository PATH [--output ABSOLUTE_PATH]');
      values[args[i]] = args[i + 1];
    }
    assert.ok(values['--repository'], 'Repository root is required');
    process.stdout.write(consoleJson(preparePlan(values['--repository'], values['--output'])) + '\n');
  } catch (error) {
    console.error('Unity validation preflight: ' + error.message);
    process.exitCode = 2;
  }
}
