-- Match file format 8, as the build before format 9 wrote it, for the storage tests.
-- Every value is invented for tests: no player, path, computer, account or key. The rows of the hexes table are left out, and the tests fill them from the map.
PRAGMA application_id=1096238916;
PRAGMA user_version=8;
CREATE TABLE hexes (
  h3_index TEXT PRIMARY KEY,
  terrain TEXT NOT NULL CHECK (terrain IN ('land', 'water', 'coastal', 'wetlands')),
  terrain_kind TEXT NOT NULL CHECK (terrain_kind IN ('water', 'coastal', 'wetlands', 'plains', 'forest', 'mountain', 'desert', 'arctic')),
  map_role TEXT CHECK (map_role IS NULL OR map_role IN ('member_land', 'sea', 'neutral_border'))
);
CREATE TABLE seats (
  seat_id TEXT PRIMARY KEY,
  seat_order INTEGER NOT NULL UNIQUE CHECK (seat_order BETWEEN 1 AND 6),
  side_code TEXT NOT NULL,
  kind TEXT NOT NULL CHECK (kind IN ('human', 'ai')),
  home_region TEXT NOT NULL,
  nickname TEXT,
  model_id TEXT,
  reasoning_effort TEXT,
  provider_sort TEXT CHECK (provider_sort IN ('throughput', 'price', 'latency', 'nitro')),
  doctrine_choice TEXT CHECK (doctrine_choice IN ('aggressive', 'balanced', 'cautious', 'random')),
  doctrine TEXT CHECK (doctrine IN ('aggressive', 'balanced', 'cautious')),
  out_turn INTEGER,
  out_by TEXT,
  out_reasons TEXT NOT NULL DEFAULT '[]',
  place INTEGER,
  consultation_count INTEGER NOT NULL DEFAULT 0,
  cost_usd REAL NOT NULL DEFAULT 0,
  think_time_ms INTEGER NOT NULL DEFAULT 0,
  offers_battles INTEGER NOT NULL DEFAULT 1,
  was_human INTEGER NOT NULL DEFAULT 0 CHECK (was_human IN (0, 1)),
  former_nickname TEXT
);
CREATE TABLE turn_state (
  id INTEGER PRIMARY KEY CHECK (id = 1),
  phase TEXT NOT NULL CHECK (phase IN ('planning', 'resolution')),
  turn_number INTEGER NOT NULL
);
CREATE TABLE game_config (key TEXT PRIMARY KEY, value TEXT NOT NULL);
CREATE TABLE units (
  id TEXT PRIMARY KEY,
  player TEXT NOT NULL,
  unit_type TEXT NOT NULL CHECK (unit_type IN ('infantry', 'armor', 'naval', 'air', 'missile')),
  display_order INTEGER,
  h3_index TEXT NOT NULL,
  birth_h3_index TEXT,
  birth_res_t_h3_index TEXT,
  birth_terrain_kind TEXT,
  birth_is_urban INTEGER,
  birth_country_name TEXT,
  birth_country_code TEXT,
  birth_area_id TEXT,
  birth_area_name TEXT,
  formed_turn INTEGER NOT NULL DEFAULT 1,
  is_mercenary INTEGER NOT NULL DEFAULT 0,
  CHECK (is_mercenary IN (0, 1) AND (is_mercenary = 0 OR (player <> 'neutral' AND unit_type <> 'missile'))),
  FOREIGN KEY (h3_index) REFERENCES hexes(h3_index)
);
CREATE TABLE unit_transport_assignments (
  land_unit_id TEXT PRIMARY KEY,
  naval_unit_id TEXT NOT NULL
);
CREATE TABLE res_s_treasury (
  player_id TEXT PRIMARY KEY,
  credits INTEGER NOT NULL DEFAULT 0 CHECK (credits >= 0)
);
CREATE TABLE res_s_control (
  h3_index TEXT PRIMARY KEY,
  controller_player_id TEXT
);
CREATE TABLE res_s_build_queue (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  h3_index TEXT NOT NULL,
  queue_index INTEGER NOT NULL,
  unit_type TEXT NOT NULL CHECK (unit_type IN ('infantry', 'armor', 'naval', 'air', 'missile', 'fortification', 'credits')),
  remaining_count INTEGER NOT NULL CHECK (remaining_count > 0),
  UNIQUE (h3_index, queue_index)
);
CREATE TABLE res_s_build_progress (
  h3_index TEXT PRIMARY KEY,
  stored_points INTEGER NOT NULL DEFAULT 0,
  keep_building INTEGER NOT NULL DEFAULT 0 CHECK (keep_building IN (0, 1)),
  keep_building_unit_type TEXT CHECK (
    keep_building_unit_type IS NULL
    OR keep_building_unit_type IN ('infantry', 'armor', 'naval', 'air', 'missile', 'fortification', 'credits')
  )
);
CREATE TABLE standing_orders (
  player_id TEXT NOT NULL,
  unit_id TEXT NOT NULL,
  order_type TEXT NOT NULL,
  params TEXT NOT NULL,
  computed_route TEXT,
  status TEXT NOT NULL,
  created_turn INTEGER NOT NULL,
  origin_hex TEXT NOT NULL,
  PRIMARY KEY (player_id, unit_id)
);
CREATE TABLE player_hex_intel (
  player_id TEXT NOT NULL,
  h3_index TEXT NOT NULL,
  seen_state TEXT NOT NULL CHECK (seen_state IN ('visible', 'stale', 'unexplored')),
  last_seen_turn INTEGER,
  PRIMARY KEY (player_id, h3_index)
);
CREATE TABLE player_unit_intel (
  player_id TEXT NOT NULL,
  enemy_unit_id TEXT NOT NULL,
  last_known_h3_index TEXT NOT NULL,
  intel_state TEXT NOT NULL CHECK (intel_state IN ('current', 'stale')),
  last_seen_turn INTEGER NOT NULL,
  stale_until_turn INTEGER,
  enemy_player TEXT,
  PRIMARY KEY (player_id, enemy_unit_id)
);
CREATE TABLE res_s_hire_orders (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  player_id TEXT NOT NULL,
  kind TEXT NOT NULL CHECK (kind IN ('raise', 'rehire')),
  h3_index TEXT NOT NULL,
  unit_type TEXT NOT NULL CHECK (unit_type IN ('infantry', 'armor', 'naval', 'air')),
  unit_count INTEGER NOT NULL CHECK (unit_count BETWEEN 1 AND 99),
  neutral_unit_id TEXT,
  created_turn INTEGER NOT NULL,
  reserved_credits INTEGER NOT NULL DEFAULT 0 CHECK (reserved_credits >= 0),
  CHECK (
    (kind = 'raise' AND neutral_unit_id IS NULL)
    OR (kind = 'rehire' AND neutral_unit_id IS NOT NULL AND unit_count = 1)
  )
);
CREATE TABLE res_s_infrastructure (
  h3_index TEXT PRIMARY KEY,
  urban_hex_count INTEGER NOT NULL DEFAULT 0,
  airport_count INTEGER NOT NULL DEFAULT 0,
  seaport_count INTEGER NOT NULL DEFAULT 0,
  fortified_count INTEGER NOT NULL DEFAULT 0,
  fortifiable_count INTEGER NOT NULL DEFAULT 0
);
CREATE TABLE res_t_feature_overrides (
  h3_index TEXT PRIMARY KEY,
  parent_h3_index TEXT NOT NULL,
  terrain_kind TEXT NOT NULL,
  is_urban INTEGER NOT NULL DEFAULT 0,
  is_airport INTEGER NOT NULL DEFAULT 0,
  is_seaport INTEGER NOT NULL DEFAULT 0,
  is_rubble INTEGER NOT NULL DEFAULT 0,
  is_fortified INTEGER NOT NULL DEFAULT 0,
  CHECK (is_fortified IN (0, 1) AND (is_fortified = 0 OR (is_urban = 1 AND is_rubble = 0)))
);
CREATE TABLE ai_memory (
  player_id TEXT NOT NULL,
  key TEXT NOT NULL,
  content TEXT NOT NULL,
  tier TEXT NOT NULL DEFAULT 'stored',
  created_turn INTEGER NOT NULL,
  expires_turn INTEGER,
  recurring_interval INTEGER,
  next_trigger_turn INTEGER,
  last_triggered_turn INTEGER,
  tags TEXT NOT NULL DEFAULT '[]',
  PRIMARY KEY (player_id, key)
);
CREATE TABLE ai_callback_subscriptions (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  player_id TEXT NOT NULL,
  event_type TEXT NOT NULL,
  params TEXT NOT NULL,
  subscribed_turn INTEGER NOT NULL
);
CREATE TABLE ai_combat_since_consultation (
  player_id TEXT NOT NULL,
  unit_id TEXT NOT NULL,
  PRIMARY KEY (player_id, unit_id)
);
CREATE TABLE ai_loss_events_since_consultation (
  player_id TEXT NOT NULL,
  turn_number INTEGER NOT NULL,
  victim_unit_id TEXT NOT NULL,
  victim_player TEXT NOT NULL,
  cause TEXT NOT NULL,
  killer_ids_json TEXT NOT NULL,
  PRIMARY KEY (player_id, turn_number, victim_unit_id)
);
CREATE TABLE turn_notes_history (
  seat_id TEXT NOT NULL,
  scope TEXT NOT NULL CHECK(scope IN ('strategic', 'tactical')),
  battle_id TEXT NOT NULL DEFAULT '',
  turn_number INTEGER NOT NULL,
  strategy_text TEXT,
  message_text TEXT,
  own_loss_json TEXT,
  enemy_loss_json TEXT,
  beat_note_json TEXT,
  PRIMARY KEY (seat_id, scope, battle_id, turn_number)
);
CREATE TABLE commander_propaganda (
  propaganda_id INTEGER PRIMARY KEY AUTOINCREMENT,
  seat_id TEXT NOT NULL,
  scope TEXT NOT NULL CHECK (scope IN ('strategic', 'tactical')),
  turn_number INTEGER NOT NULL,
  battle_id TEXT NOT NULL DEFAULT '',
  beat_number INTEGER NOT NULL DEFAULT 0,
  body TEXT NOT NULL,
  UNIQUE (seat_id, scope, turn_number, battle_id, beat_number)
);
CREATE TABLE side_messages (
  message_id INTEGER PRIMARY KEY AUTOINCREMENT,
  from_seat_id TEXT NOT NULL,
  to_seat_id TEXT NOT NULL,
  status TEXT NOT NULL CHECK (status IN ('staged', 'sent')),
  body TEXT NOT NULL,
  scope TEXT NOT NULL CHECK (scope IN ('strategic', 'tactical')),
  turn_number INTEGER NOT NULL,
  battle_id TEXT NOT NULL DEFAULT '',
  beat_number INTEGER NOT NULL DEFAULT 0,
  seen_by_recipient INTEGER NOT NULL DEFAULT 0 CHECK (seen_by_recipient IN (0, 1)),
  CHECK (from_seat_id <> to_seat_id)
);
CREATE TABLE side_stances (
  seat_id TEXT NOT NULL,
  toward_seat_id TEXT NOT NULL,
  stance TEXT NOT NULL CHECK (stance IN ('hostile', 'wary', 'neutral', 'cordial', 'friendly')),
  reason TEXT NOT NULL,
  updated_turn INTEGER NOT NULL,
  trust INTEGER CHECK (trust IS NULL OR trust BETWEEN 0 AND 4),
  threat INTEGER CHECK (threat IS NULL OR threat BETWEEN 0 AND 4),
  PRIMARY KEY (seat_id, toward_seat_id),
  CHECK (seat_id <> toward_seat_id)
);
CREATE TABLE side_agreements (
  agreement_id INTEGER PRIMARY KEY AUTOINCREMENT,
  seat_id TEXT NOT NULL,
  counterpart_seat_id TEXT NOT NULL,
  kind TEXT NOT NULL CHECK (kind IN ('non_aggression', 'ceasefire_in_place', 'no_entry_zone', 'joint_action', 'information_sharing')),
  terms TEXT NOT NULL,
  zone_h3_json TEXT NOT NULL DEFAULT '[]',
  against_seat_id TEXT,
  start_turn INTEGER NOT NULL,
  end_turn INTEGER NOT NULL,
  status TEXT NOT NULL CHECK (status IN ('proposed', 'active', 'ended', 'broken_by_them', 'broken_by_me')),
  intent TEXT NOT NULL CHECK (intent IN ('keep', 'opportunistic', 'plan_to_break')),
  reason TEXT NOT NULL,
  updated_turn INTEGER NOT NULL,
  decision TEXT CHECK (decision IS NULL OR decision IN ('keep', 'break')),
  decision_reason TEXT,
  decision_turn INTEGER,
  CHECK (seat_id <> counterpart_seat_id),
  CHECK (end_turn >= start_turn)
);
CREATE TABLE relations_history (
  kind TEXT NOT NULL CHECK (kind IN ('stance', 'agreement', 'version', 'verdict', 'attack', 'posture')),
  turn_number INTEGER NOT NULL,
  key_a TEXT NOT NULL,
  key_b TEXT NOT NULL,
  record_json TEXT NOT NULL,
  PRIMARY KEY (kind, turn_number, key_a, key_b)
);
CREATE TABLE statistics_history (
  kind TEXT NOT NULL CHECK (kind IN ('side', 'taken')),
  turn_number INTEGER NOT NULL,
  key_a TEXT NOT NULL,
  key_b TEXT NOT NULL,
  record_json TEXT NOT NULL,
  PRIMARY KEY (kind, turn_number, key_a, key_b)
);
CREATE TABLE match_records (
  sequence INTEGER PRIMARY KEY AUTOINCREMENT,
  step_key TEXT NOT NULL,
  kind TEXT NOT NULL CHECK (kind IN ('frame', 'event')),
  record_type TEXT NOT NULL,
  record_version INTEGER NOT NULL,
  scope TEXT NOT NULL CHECK (scope IN ('strategic', 'tactical')),
  turn_number INTEGER NOT NULL,
  battle_id TEXT NOT NULL DEFAULT '',
  beat_number INTEGER NOT NULL DEFAULT 0,
  seat_id TEXT,
  payload BLOB NOT NULL
);
CREATE INDEX match_records_step ON match_records (turn_number, battle_id, beat_number);
INSERT INTO seats VALUES ('seat1', 1, 'h1', 'human', 'puerto_rico_leeward_islands', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, '[]', NULL, 0, 0, 0, 1, 0, NULL);
INSERT INTO seats VALUES ('seat2', 2, 'a1', 'ai', 'hispaniola', NULL, NULL, NULL, NULL, 'balanced', 'balanced', NULL, NULL, '[]', NULL, 0, 0, 0, 1, 0, NULL);
INSERT INTO turn_state VALUES (1, 'planning', 1);
INSERT INTO game_config VALUES ('match_id', '11111111111111111111111111111111');
INSERT INTO game_config VALUES ('scenario_id', 'region_vs_region');
INSERT INTO game_config VALUES ('save_app_version', '1.0.0');
INSERT INTO game_config VALUES ('game_map_id', 'caribbean');
INSERT INTO game_config VALUES ('game_seed', '4294967290');
INSERT INTO game_config VALUES ('game_size', 'medium');
INSERT INTO game_config VALUES ('fog_of_war_enabled', '0');
INSERT INTO game_config VALUES ('victory_rule', 'most_city_hexes_at_turn_limit');
INSERT INTO game_config VALUES ('turn_limit', '30');
INSERT INTO game_config VALUES ('origin_bonus_enabled', '1');
INSERT INTO game_config VALUES ('origin_bonus_level', 'high');
INSERT INTO game_config VALUES ('terrain_bonus_enabled', '0');
INSERT INTO game_config VALUES ('terrain_bonus_level', 'low');
INSERT INTO game_config VALUES ('weather_bonus_enabled', '1');
INSERT INTO game_config VALUES ('weather_bonus_level', 'low');
INSERT INTO game_config VALUES ('tech_bonus_enabled', '1');
INSERT INTO game_config VALUES ('tech_bonus_level', 'low');
INSERT INTO game_config VALUES ('start_month', '12');
INSERT INTO game_config VALUES ('unit_id_sequence_seat1_infantry', '1');
INSERT INTO game_config VALUES ('unit_display_sequence_seat1_infantry', '1');
INSERT INTO game_config VALUES ('unit_id_sequence_seat1_armor', '2');
INSERT INTO game_config VALUES ('unit_display_sequence_seat1_armor', '2');
INSERT INTO game_config VALUES ('unit_id_sequence_seat1_naval', '1');
INSERT INTO game_config VALUES ('unit_display_sequence_seat1_naval', '1');
INSERT INTO game_config VALUES ('unit_id_sequence_seat1_air', '1');
INSERT INTO game_config VALUES ('unit_display_sequence_seat1_air', '1');
INSERT INTO game_config VALUES ('unit_id_sequence_seat2_infantry', '1');
INSERT INTO game_config VALUES ('unit_display_sequence_seat2_infantry', '1');
INSERT INTO game_config VALUES ('unit_id_sequence_seat2_armor', '2');
INSERT INTO game_config VALUES ('unit_display_sequence_seat2_armor', '2');
INSERT INTO game_config VALUES ('unit_id_sequence_seat2_naval', '1');
INSERT INTO game_config VALUES ('unit_display_sequence_seat2_naval', '1');
INSERT INTO game_config VALUES ('unit_id_sequence_seat2_air', '1');
INSERT INTO game_config VALUES ('unit_display_sequence_seat2_air', '1');
INSERT INTO game_config VALUES ('queue_paused_hexes', '{}');
INSERT INTO game_config VALUES ('unit_origin_details', '{"a1-a1":{"country":{"name":"Dominican Rep.","code":"DO"},"area":{"id":"DO","name":"DO","countryCode":"DO","subdivisionCode":null}},"a1-i1":{"country":{"name":"Dominican Rep.","code":"DO"},"area":{"id":"DO","name":"DO","countryCode":"DO","subdivisionCode":null}},"a1-n1":{"country":{"name":"Dominican Rep.","code":"DO"},"area":{"id":"DO","name":"DO","countryCode":"DO","subdivisionCode":null}},"a1-t1":{"country":{"name":"Dominican Rep.","code":"DO"},"area":{"id":"DO","name":"DO","countryCode":"DO","subdivisionCode":null}},"a1-t2":{"country":{"name":"Dominican Rep.","code":"DO"},"area":{"id":"DO","name":"DO","countryCode":"DO","subdivisionCode":null}},"h1-a1":{"country":{"name":"St. Kitts and Nevis","code":"KN"},"area":{"id":"KN","name":"KN","countryCode":"KN","subdivisionCode":null}},"h1-i1":{"country":{"name":"Puerto Rico","code":"PR"},"area":{"id":"PR","name":"PR","countryCode":"PR","subdivisionCode":null}},"h1-n1":{"country":{"name":"U.S. Virgin Is.","code":"VI"},"area":{"id":"VI","name":"VI","countryCode":"VI","subdivisionCode":null}},"h1-t1":{"country":{"name":"Puerto Rico","code":"PR"},"area":{"id":"PR","name":"PR","countryCode":"PR","subdivisionCode":null}},"h1-t2":{"country":{"name":"Puerto Rico","code":"PR"},"area":{"id":"PR","name":"PR","countryCode":"PR","subdivisionCode":null}}}');
INSERT INTO game_config VALUES ('hire_next_numbers', '{"seat1":1,"seat2":1}');
INSERT INTO game_config VALUES ('hire_order_numbers', '{"seat1":[],"seat2":[]}');
INSERT INTO game_config VALUES ('last_turn_reports', '{}');
INSERT INTO game_config VALUES ('ai_messages', '0');
INSERT INTO game_config VALUES ('side_agreement_options', '{"non_aggression":"off","ceasefire_in_place":"exclusive","no_entry_zone":"unlimited","joint_action":"off","information_sharing":"exclusive"}');
INSERT INTO game_config VALUES ('knocked_out_messages', '1');
INSERT INTO game_config VALUES ('reveal_direct_messages', '1');
INSERT INTO game_config VALUES ('ai_only_battles', 'none');
INSERT INTO game_config VALUES ('ai_only_beat_limit', '30');
INSERT INTO game_config VALUES ('human_battles', 'off');
INSERT INTO game_config VALUES ('battle_fought_this_turn', '[]');
INSERT INTO game_config VALUES ('battles_this_turn', '0');
INSERT INTO game_config VALUES ('strategic_previous_hexes_json_v1', '[]');
INSERT INTO game_config VALUES ('sight_cues', '1');
INSERT INTO game_config VALUES ('sight_cue_seen_units', '{}');
INSERT INTO units VALUES ('h1-i1', 'seat1', 'infantry', 1, '834ceafffffffff', '834ceafffffffff', '864cea8afffffff', 'coastal', 0, 'Puerto Rico', 'PR', 'PR', 'PR', 1, 0);
INSERT INTO units VALUES ('h1-t1', 'seat1', 'armor', 1, '834ceafffffffff', '834ceafffffffff', '864cea987ffffff', 'plains', 0, 'Puerto Rico', 'PR', 'PR', 'PR', 1, 0);
INSERT INTO units VALUES ('h1-t2', 'seat1', 'armor', 2, '834ceefffffffff', '834ceefffffffff', '864cee7b7ffffff', 'wetlands', 1, 'Puerto Rico', 'PR', 'PR', 'PR', 1, 0);
INSERT INTO units VALUES ('h1-n1', 'seat1', 'naval', 1, '834ce9fffffffff', '834ce9fffffffff', '864ce9487ffffff', 'wetlands', 0, 'U.S. Virgin Is.', 'VI', 'VI', 'VI', 1, 0);
INSERT INTO units VALUES ('h1-a1', 'seat1', 'air', 1, '835e4afffffffff', '835e4afffffffff', '865e4a30fffffff', 'wetlands', 1, 'St. Kitts and Nevis', 'KN', 'KN', 'KN', 1, 0);
INSERT INTO units VALUES ('a1-i1', 'seat2', 'infantry', 1, '834cd6fffffffff', '834cd6fffffffff', '864cd652fffffff', 'mountain', 0, 'Dominican Rep.', 'DO', 'DO', 'DO', 1, 0);
INSERT INTO units VALUES ('a1-t1', 'seat2', 'armor', 1, '834cd6fffffffff', '834cd6fffffffff', '864cd640fffffff', 'mountain', 0, 'Dominican Rep.', 'DO', 'DO', 'DO', 1, 0);
INSERT INTO units VALUES ('a1-t2', 'seat2', 'armor', 2, '834c89fffffffff', '834c89fffffffff', '864c89457ffffff', 'forest', 0, 'Dominican Rep.', 'DO', 'DO', 'DO', 1, 0);
INSERT INTO units VALUES ('a1-n1', 'seat2', 'naval', 1, '834cd2fffffffff', '834cd2fffffffff', '864cd2db7ffffff', 'forest', 0, 'Dominican Rep.', 'DO', 'DO', 'DO', 1, 0);
INSERT INTO units VALUES ('a1-a1', 'seat2', 'air', 1, '834cd5fffffffff', '834cd5fffffffff', '864cd5107ffffff', 'wetlands', 1, 'Dominican Rep.', 'DO', 'DO', 'DO', 1, 0);
INSERT INTO res_s_treasury VALUES ('seat1', 0);
INSERT INTO res_s_treasury VALUES ('seat2', 0);
INSERT INTO res_s_control VALUES ('834c88fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834c89fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834c8afffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834c8bfffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834c8dfffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834c99fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834cc0fffffffff', 'seat1');
INSERT INTO res_s_control VALUES ('834cc2fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834cc4fffffffff', 'seat1');
INSERT INTO res_s_control VALUES ('834cc5fffffffff', 'seat1');
INSERT INTO res_s_control VALUES ('834cc6fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834cd0fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834cd2fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834cd4fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834cd5fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834cd6fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834ce8fffffffff', 'seat1');
INSERT INTO res_s_control VALUES ('834ce9fffffffff', 'seat1');
INSERT INTO res_s_control VALUES ('834ceafffffffff', 'seat1');
INSERT INTO res_s_control VALUES ('834cebfffffffff', 'seat1');
INSERT INTO res_s_control VALUES ('834cedfffffffff', 'seat1');
INSERT INTO res_s_control VALUES ('834ceefffffffff', 'seat1');
INSERT INTO res_s_control VALUES ('834cf2fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834cf3fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('834d49fffffffff', 'seat1');
INSERT INTO res_s_control VALUES ('834d4bfffffffff', 'seat1');
INSERT INTO res_s_control VALUES ('835e4afffffffff', 'seat1');
INSERT INTO res_s_control VALUES ('835e59fffffffff', 'seat1');
INSERT INTO res_s_control VALUES ('836720fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('836722fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('836724fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('836725fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('836726fffffffff', 'seat2');
INSERT INTO res_s_control VALUES ('836735fffffffff', 'seat2');
INSERT INTO res_s_infrastructure VALUES ('834404fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834406fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834410fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834414fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834415fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834416fffffffff', 2, 0, 0, 0, 2);
INSERT INTO res_s_infrastructure VALUES ('834420fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834422fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834423fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834424fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834426fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834430fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834431fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834432fffffffff', 13, 1, 1, 0, 13);
INSERT INTO res_s_infrastructure VALUES ('834433fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834434fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834435fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834436fffffffff', 0, 0, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834480fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834481fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834482fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834483fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834484fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834485fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834486fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83448cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83448efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834490fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834491fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834492fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834493fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834494fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834495fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834496fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834498fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83449afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83449cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83449dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83449efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8344a0fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8344a1fffffffff', 104, 2, 2, 0, 104);
INSERT INTO res_s_infrastructure VALUES ('8344a2fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8344a3fffffffff', 3, 1, 1, 0, 3);
INSERT INTO res_s_infrastructure VALUES ('8344a4fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8344a5fffffffff', 1, 0, 0, 0, 1);
INSERT INTO res_s_infrastructure VALUES ('8344a6fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8344aafffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8344aefffffffff', 40, 1, 0, 0, 40);
INSERT INTO res_s_infrastructure VALUES ('8344b0fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8344b1fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8344b2fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8344b3fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8344b4fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8344b5fffffffff', 5, 1, 1, 0, 5);
INSERT INTO res_s_infrastructure VALUES ('8344b6fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834510fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834511fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834512fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834513fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834516fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834518fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834519fffffffff', 1, 0, 0, 0, 1);
INSERT INTO res_s_infrastructure VALUES ('83451afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83451bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83451cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83451dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83451efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834580fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834581fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834582fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834583fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834584fffffffff', 0, 1, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834585fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834586fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834588fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834589fffffffff', 0, 1, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83458afffffffff', 0, 0, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83458bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83458cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83458dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83458efffffffff', 0, 0, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834590fffffffff', 0, 0, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834591fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834592fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834593fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834594fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834595fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834596fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834598fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834599fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83459afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83459bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83459cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83459dfffffffff', 0, 0, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83459efffffffff', 0, 1, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345a0fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345a1fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345a2fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345a3fffffffff', 0, 1, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345a4fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345a5fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345a6fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345a8fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345a9fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345aafffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345abfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345acfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345adfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345aefffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345b0fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345b1fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345b2fffffffff', 0, 1, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345b3fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345b4fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345b5fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8345b6fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c10fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c11fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c12fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c13fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c16fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c18fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c19fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c1afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c1bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c1cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c1dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c1efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c29fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c2bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c80fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c81fffffffff', 0, 0, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c82fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c83fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c84fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c85fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c86fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c88fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c89fffffffff', 0, 1, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c8afffffffff', 0, 0, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c8bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c8cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c8dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c8efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c90fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c91fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c92fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c93fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c94fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c95fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c96fffffffff', 0, 1, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c98fffffffff', 0, 0, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c99fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c9afffffffff', 0, 1, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c9bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c9cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c9dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834c9efffffffff', 0, 0, 2, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ca0fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ca1fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ca2fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ca3fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ca4fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ca5fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ca6fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ca8fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ca9fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834caafffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cabfffffffff', 0, 1, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cacfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cadfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834caefffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cb0fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cb1fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cb2fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cb3fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cb4fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cb5fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cb6fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cc0fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cc1fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cc2fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cc3fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cc4fffffffff', 0, 0, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cc5fffffffff', 19, 0, 3, 0, 19);
INSERT INTO res_s_infrastructure VALUES ('834cc6fffffffff', 2, 1, 0, 0, 2);
INSERT INTO res_s_infrastructure VALUES ('834cc8fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cc9fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ccafffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ccbfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cccfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ccdfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ccefffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cd0fffffffff', 3, 0, 1, 0, 3);
INSERT INTO res_s_infrastructure VALUES ('834cd1fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cd2fffffffff', 0, 0, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cd3fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cd4fffffffff', 16, 0, 1, 0, 16);
INSERT INTO res_s_infrastructure VALUES ('834cd5fffffffff', 4, 1, 0, 0, 4);
INSERT INTO res_s_infrastructure VALUES ('834cd6fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cd8fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cd9fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cdafffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cdbfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cdcfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cddfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cdefffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ce0fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ce1fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ce2fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ce3fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ce4fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ce5fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ce6fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ce8fffffffff', 0, 1, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ce9fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ceafffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cebfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cecfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cedfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834ceefffffffff', 22, 1, 1, 0, 22);
INSERT INTO res_s_infrastructure VALUES ('834cf0fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cf1fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cf2fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cf3fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cf4fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cf5fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834cf6fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d48fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d49fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d4afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d4bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d4cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d4dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d4efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d58fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d59fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d5afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d5bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d5dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d69fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d6bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d8bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d92fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d93fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d98fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d99fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d9afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d9bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('834d9efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e08fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e09fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e0bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e0cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e0dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e28fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e29fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e2afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e2bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e2cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e2dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e2efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e40fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e41fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e42fffffffff', 0, 0, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e43fffffffff', 4, 0, 2, 0, 4);
INSERT INTO res_s_infrastructure VALUES ('835e44fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e45fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e46fffffffff', 7, 0, 1, 0, 7);
INSERT INTO res_s_infrastructure VALUES ('835e48fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e49fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e4afffffffff', 5, 1, 1, 0, 5);
INSERT INTO res_s_infrastructure VALUES ('835e4bfffffffff', 0, 1, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e4cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e4dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e4efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e50fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e51fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e52fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e53fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e54fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e55fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e56fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e58fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e59fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e5afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e5bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e5cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e5dfffffffff', 2, 1, 2, 0, 2);
INSERT INTO res_s_infrastructure VALUES ('835e5efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e60fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e61fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e62fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e63fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e64fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e65fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e66fffffffff', 0, 1, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e68fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e69fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e6afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e6bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e6cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e6dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e6efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e70fffffffff', 7, 1, 1, 0, 7);
INSERT INTO res_s_infrastructure VALUES ('835e71fffffffff', 0, 1, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e72fffffffff', 1, 0, 0, 0, 1);
INSERT INTO res_s_infrastructure VALUES ('835e73fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e74fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e75fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835e76fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835ee1fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835ee5fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835ee8fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835ee9fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835eecfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835eedfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835eeefffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835f53fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835f58fffffffff', 11, 0, 1, 0, 11);
INSERT INTO res_s_infrastructure VALUES ('835f59fffffffff', 4, 0, 0, 0, 4);
INSERT INTO res_s_infrastructure VALUES ('835f5afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835f5bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('835f5efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836700fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836701fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836702fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836703fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836704fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836705fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836706fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836708fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836709fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83670afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83670bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83670cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83670dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83670efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836710fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836711fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836712fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836713fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836714fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836715fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836716fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83671cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83671dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83671efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836720fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836721fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836722fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836723fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836724fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836725fffffffff', 5, 1, 3, 0, 5);
INSERT INTO res_s_infrastructure VALUES ('836726fffffffff', 0, 0, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836728fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836729fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83672afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83672bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83672cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83672dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83672efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836730fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836731fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836732fffffffff', 11, 1, 1, 0, 11);
INSERT INTO res_s_infrastructure VALUES ('836733fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836734fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836735fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836736fffffffff', 0, 0, 2, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836740fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836741fffffffff', 22, 1, 1, 0, 22);
INSERT INTO res_s_infrastructure VALUES ('836744fffffffff', 0, 0, 1, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836745fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836746fffffffff', 7, 1, 1, 0, 7);
INSERT INTO res_s_infrastructure VALUES ('836754fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836755fffffffff', 19, 0, 0, 0, 19);
INSERT INTO res_s_infrastructure VALUES ('836760fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836761fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836762fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836763fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836764fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836765fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836766fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836768fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836769fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83676afffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83676bfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83676cfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83676dfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('83676efffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836770fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836771fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836772fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836773fffffffff', 7, 1, 2, 0, 7);
INSERT INTO res_s_infrastructure VALUES ('836774fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836775fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('836776fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8367a0fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8367a1fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8367a2fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8367a3fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8367a4fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8367a5fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8367a6fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8367acfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8367adfffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8367aefffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8367b4fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_s_infrastructure VALUES ('8367b5fffffffff', 0, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864416a37ffffff', '834416fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864416b8fffffff', '834416fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864432137ffffff', '834432fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864432417ffffff', '834432fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864432427ffffff', '834432fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864432437ffffff', '834432fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864432507ffffff', '834432fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86443250fffffff', '834432fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864432517ffffff', '834432fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86443251fffffff', '834432fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864432527ffffff', '834432fffffffff', 'plains', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86443252fffffff', '834432fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864432557ffffff', '834432fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864432577ffffff', '834432fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86443258fffffff', '834432fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644325afffffff', '834432fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864432cdfffffff', '834432fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864436cf7ffffff', '834436fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1007ffffff', '8344a1fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a100fffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1027ffffff', '8344a1fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a102fffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1047ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a104fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1057ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a105fffffff', '8344a1fffffffff', 'plains', 1, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1067ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a106fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1077ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a10cfffffff', '8344a1fffffffff', 'coastal', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a10e7ffffff', '8344a1fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a10efffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1107ffffff', '8344a1fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a110fffffff', '8344a1fffffffff', 'coastal', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a111fffffff', '8344a1fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a112fffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1147ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a114fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1157ffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a115fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1167ffffff', '8344a1fffffffff', 'plains', 1, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a116fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1177ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1207ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a120fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1217ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a121fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1227ffffff', '8344a1fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a122fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1237ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1287ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a128fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1297ffffff', '8344a1fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a129fffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a12a7ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a12afffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a12b7ffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a12c7ffffff', '8344a1fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a12d7ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a12dfffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a12e7ffffff', '8344a1fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a12f7ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1307ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a130fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1317ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a131fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1327ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a132fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1337ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1387ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a138fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1397ffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a139fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a13a7ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a13afffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a13b7ffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a176fffffff', '8344a1fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1807ffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a180fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a181fffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1827ffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a182fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1847ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a184fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1857ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a185fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1867ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a186fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1877ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a18c7ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a18cfffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a18d7ffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a18dfffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a18e7ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a18efffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a18f7ffffff', '8344a1fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a190fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1947ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1957ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a195fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1967ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1977ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1a17ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1a87ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1a8fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1a97ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1a9fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1aa7ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1aafffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1ab7ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1ad7ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1adfffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1af7ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1b17ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1b37ffffff', '8344a1fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1b87ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1b8fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1b97ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1b9fffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1ba7ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1bafffffff', '8344a1fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a1bb7ffffff', '8344a1fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a3687ffffff', '8344a3fffffffff', 'plains', 1, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a368fffffff', '8344a3fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a36afffffff', '8344a3fffffffff', 'plains', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644a52dfffffff', '8344a5fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae807ffffff', '8344aefffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae80fffffff', '8344aefffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae81fffffff', '8344aefffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae827ffffff', '8344aefffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae82fffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae837ffffff', '8344aefffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae847ffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae84fffffff', '8344aefffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae857ffffff', '8344aefffffffff', 'plains', 1, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae85fffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae867ffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae86fffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae877ffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae8cfffffff', '8344aefffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae8e7ffffff', '8344aefffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae8efffffff', '8344aefffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae907ffffff', '8344aefffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae90fffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae91fffffff', '8344aefffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae927ffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae92fffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae937ffffff', '8344aefffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae947ffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae94fffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae957ffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae95fffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644ae977ffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644aea17ffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644aea87ffffff', '8344aefffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644aeaa7ffffff', '8344aefffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644aeaafffffff', '8344aefffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644aeb17ffffff', '8344aefffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644aeb37ffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644aeb87ffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644aeb8fffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644aeb97ffffff', '8344aefffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644aeb9fffffff', '8344aefffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644aeba7ffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644aebafffffff', '8344aefffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644aebb7ffffff', '8344aefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644b561fffffff', '8344b5fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644b5677ffffff', '8344b5fffffffff', 'wetlands', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644b568fffffff', '8344b5fffffffff', 'wetlands', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644b56afffffff', '8344b5fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644b56e7ffffff', '8344b5fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8644b56f7ffffff', '8344b5fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864519b4fffffff', '834519fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86458460fffffff', '834584fffffffff', 'coastal', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864589d1fffffff', '834589fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864589da7ffffff', '834589fffffffff', 'plains', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86458a107ffffff', '83458afffffffff', 'coastal', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86458ea87ffffff', '83458efffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8645900c7ffffff', '834590fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86459d327ffffff', '83459dfffffffff', 'coastal', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86459e927ffffff', '83459efffffffff', 'plains', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86459ecb7ffffff', '83459efffffffff', 'coastal', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8645a3347ffffff', '8345a3fffffffff', 'wetlands', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8645b2227ffffff', '8345b2fffffffff', 'wetlands', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8645b230fffffff', '8345b2fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864c81867ffffff', '834c81fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864c8996fffffff', '834c89fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864c89a17ffffff', '834c89fffffffff', 'plains', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864c8a2afffffff', '834c8afffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864c9696fffffff', '834c96fffffffff', 'wetlands', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864c98817ffffff', '834c98fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864c9a527ffffff', '834c9afffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864c9acd7ffffff', '834c9afffffffff', 'wetlands', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864c9e467ffffff', '834c9efffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864c9e5a7ffffff', '834c9efffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cabc07ffffff', '834cabfffffffff', 'coastal', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc424fffffff', '834cc4fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc52b7ffffff', '834cc5fffffffff', 'wetlands', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc5387ffffff', '834cc5fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc5397ffffff', '834cc5fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc539fffffff', '834cc5fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc5487ffffff', '834cc5fffffffff', 'coastal', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc548fffffff', '834cc5fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc54a7ffffff', '834cc5fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc54afffffff', '834cc5fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc5747ffffff', '834cc5fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc574fffffff', '834cc5fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc575fffffff', '834cc5fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc5767ffffff', '834cc5fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc576fffffff', '834cc5fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc589fffffff', '834cc5fffffffff', 'plains', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc5b27ffffff', '834cc5fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc5b2fffffff', '834cc5fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc5b47ffffff', '834cc5fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc5b67ffffff', '834cc5fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc5b6fffffff', '834cc5fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc5b77ffffff', '834cc5fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc602fffffff', '834cc6fffffffff', 'plains', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc668fffffff', '834cc6fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cc66f7ffffff', '834cc6fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd090fffffff', '834cd0fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd092fffffff', '834cd0fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd0977ffffff', '834cd0fffffffff', 'coastal', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd2937ffffff', '834cd2fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd420fffffff', '834cd4fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd4247ffffff', '834cd4fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd424fffffff', '834cd4fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd4257ffffff', '834cd4fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd425fffffff', '834cd4fffffffff', 'wetlands', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd4267ffffff', '834cd4fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd4277ffffff', '834cd4fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd428fffffff', '834cd4fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd42afffffff', '834cd4fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd42c7ffffff', '834cd4fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd42cfffffff', '834cd4fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd42d7ffffff', '834cd4fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd42dfffffff', '834cd4fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd42e7ffffff', '834cd4fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd42efffffff', '834cd4fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd42f7ffffff', '834cd4fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd5107ffffff', '834cd5fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd5127ffffff', '834cd5fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd512fffffff', '834cd5fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd552fffffff', '834cd5fffffffff', 'wetlands', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cd58d7ffffff', '834cd5fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864ce8077ffffff', '834ce8fffffffff', 'coastal', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864ce8b5fffffff', '834ce8fffffffff', 'wetlands', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee45fffffff', '834ceefffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee4c7ffffff', '834ceefffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee4cfffffff', '834ceefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee4d7ffffff', '834ceefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee4dfffffff', '834ceefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee4efffffff', '834ceefffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee4f7ffffff', '834ceefffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee607ffffff', '834ceefffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee617ffffff', '834ceefffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee627ffffff', '834ceefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee62fffffff', '834ceefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee637ffffff', '834ceefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee6a7ffffff', '834ceefffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee717ffffff', '834ceefffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee71fffffff', '834ceefffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee787ffffff', '834ceefffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee78fffffff', '834ceefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee797ffffff', '834ceefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee79fffffff', '834ceefffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee7a7ffffff', '834ceefffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee7afffffff', '834ceefffffffff', 'wetlands', 1, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('864cee7b7ffffff', '834ceefffffffff', 'wetlands', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e42a6fffffff', '835e42fffffffff', 'coastal', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e436c7ffffff', '835e43fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e436d7ffffff', '835e43fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e436dfffffff', '835e43fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e436f7ffffff', '835e43fffffffff', 'wetlands', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e43767ffffff', '835e43fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e46207ffffff', '835e46fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e46217ffffff', '835e46fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e46237ffffff', '835e46fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e462a7ffffff', '835e46fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e46387ffffff', '835e46fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e4638fffffff', '835e46fffffffff', 'wetlands', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e4639fffffff', '835e46fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e4a307ffffff', '835e4afffffffff', 'coastal', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e4a30fffffff', '835e4afffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e4a317ffffff', '835e4afffffffff', 'wetlands', 1, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e4a31fffffff', '835e4afffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e4a3afffffff', '835e4afffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e4b68fffffff', '835e4bfffffffff', 'coastal', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e4b697ffffff', '835e4bfffffffff', 'coastal', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e5d28fffffff', '835e5dfffffffff', 'wetlands', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e5d2d7ffffff', '835e5dfffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e5d2f7ffffff', '835e5dfffffffff', 'wetlands', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e5da6fffffff', '835e5dfffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e66707ffffff', '835e66fffffffff', 'coastal', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e6671fffffff', '835e66fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e70487ffffff', '835e70fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e7048fffffff', '835e70fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e70497ffffff', '835e70fffffffff', 'wetlands', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e7049fffffff', '835e70fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e704c7ffffff', '835e70fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e704d7ffffff', '835e70fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e704dfffffff', '835e70fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e704f7ffffff', '835e70fffffffff', 'coastal', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e71667ffffff', '835e71fffffffff', 'coastal', 0, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e71bafffffff', '835e71fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865e72b2fffffff', '835e72fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f58247ffffff', '835f58fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f5824fffffff', '835f58fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f58257ffffff', '835f58fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f5825fffffff', '835f58fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f5826fffffff', '835f58fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f582e7ffffff', '835f58fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f582efffffff', '835f58fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f58367ffffff', '835f58fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f58ac7ffffff', '835f58fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f58ad7ffffff', '835f58fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f58ae7ffffff', '835f58fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f58af7ffffff', '835f58fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f59507ffffff', '835f59fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f59517ffffff', '835f59fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f5951fffffff', '835f59fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('865f59537ffffff', '835f59fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86672526fffffff', '836725fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667254f7ffffff', '836725fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866725c0fffffff', '836725fffffffff', 'plains', 1, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866725c17ffffff', '836725fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866725c1fffffff', '836725fffffffff', 'wetlands', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866725ce7ffffff', '836725fffffffff', 'mountain', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866725cf7ffffff', '836725fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86672656fffffff', '836726fffffffff', 'coastal', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667328a7ffffff', '836732fffffffff', 'wetlands', 1, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667328b7ffffff', '836732fffffffff', 'wetlands', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866732987ffffff', '836732fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86673298fffffff', '836732fffffffff', 'mountain', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866732997ffffff', '836732fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86673299fffffff', '836732fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667329b7ffffff', '836732fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866732d47ffffff', '836732fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866732d4fffffff', '836732fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866732d67ffffff', '836732fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866732d6fffffff', '836732fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667362e7ffffff', '836736fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667364efffffff', '836736fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866741207ffffff', '836741fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86674120fffffff', '836741fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866741217ffffff', '836741fffffffff', 'wetlands', 1, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86674121fffffff', '836741fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866741227ffffff', '836741fffffffff', 'coastal', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866741237ffffff', '836741fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866741247ffffff', '836741fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86674124fffffff', '836741fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866741257ffffff', '836741fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86674125fffffff', '836741fffffffff', 'mountain', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866741267ffffff', '836741fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86674126fffffff', '836741fffffffff', 'mountain', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866741277ffffff', '836741fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667412a7ffffff', '836741fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667412c7ffffff', '836741fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667412cfffffff', '836741fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667412d7ffffff', '836741fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667412dfffffff', '836741fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667412e7ffffff', '836741fffffffff', 'mountain', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667412efffffff', '836741fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667412f7ffffff', '836741fffffffff', 'forest', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86674138fffffff', '836741fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866744687ffffff', '836744fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866746007ffffff', '836746fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86674600fffffff', '836746fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866746017ffffff', '836746fffffffff', 'plains', 1, 1, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86674601fffffff', '836746fffffffff', 'wetlands', 1, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86674602fffffff', '836746fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667460afffffff', '836746fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667460e7ffffff', '836746fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86675520fffffff', '836755fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86675521fffffff', '836755fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86675528fffffff', '836755fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667552afffffff', '836755fffffffff', 'desert', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667552c7ffffff', '836755fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667552d7ffffff', '836755fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667552e7ffffff', '836755fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667552f7ffffff', '836755fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86675540fffffff', '836755fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866755447ffffff', '836755fffffffff', 'desert', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86675544fffffff', '836755fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866755457ffffff', '836755fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86675545fffffff', '836755fffffffff', 'desert', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866755477ffffff', '836755fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667554cfffffff', '836755fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667554e7ffffff', '836755fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667554efffffff', '836755fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866755797ffffff', '836755fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667557b7ffffff', '836755fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86677360fffffff', '836773fffffffff', 'wetlands', 0, 0, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866773637ffffff', '836773fffffffff', 'plains', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866773717ffffff', '836773fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86677371fffffff', '836773fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('866773787ffffff', '836773fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('86677378fffffff', '836773fffffffff', 'wetlands', 1, 1, 1, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667737a7ffffff', '836773fffffffff', 'coastal', 1, 0, 0, 0, 0);
INSERT INTO res_t_feature_overrides VALUES ('8667737afffffff', '836773fffffffff', 'wetlands', 1, 0, 0, 0, 0);
INSERT INTO side_messages VALUES (2, 'seat1', 'seat2', 'sent', 'We offer peace.', 'strategic', 3, '', 0, 1);
INSERT INTO side_messages VALUES (5, 'seat2', 'public', 'sent', 'To everyone: hold your ships.', 'strategic', 4, '', 0, 0);
INSERT INTO side_messages VALUES (6, 'seat1', 'seat2', 'staged', 'Draft for a seat.', 'strategic', 1, '', 0, 0);
INSERT INTO side_messages VALUES (7, 'seat1', 'public', 'staged', 'Draft for Public.', 'strategic', 1, '', 0, 0);
INSERT INTO match_records VALUES (1, 's1', 'event', 'note', 1, 'strategic', 1, '', 0, NULL, X'AB560A49AD2851B25272CC53C8CC2B4BCD2B494D51C8CB2F49D553AA0500');
INSERT INTO match_records VALUES (2, 's1', 'frame', 'frame', 1, 'strategic', 1, '', 0, NULL, X'AA562A4E4D2C2956B2AA564ACECF29CDCD2B56B28A068BC567A628E94058F94529A945204E664A6A7C727E4AAA928E5276661E483E233F3735BE28353D333F4F4947292F33393B2F3117249F9B9F929A0331A32835B1383F2F332F3D3E352D2DBFA8444947A9A028BF2C3325B528BE18C24FC94F2E29CACC4B8D4FCEC8CF4C06E9878928E928E59796C4979416812C0031932AA16210738B41C6E524823525E7E71597E694249664E6E7C527E797E681EC4ACE2F2E892F2D06B9B62423332F3BBE243337353E17A42F3F2D2DB5A8383E29B1A424271524509E581C9F519A9B08B22B2DBF2837B5281EEEA7581DA5A2FC7250F84002C85049C7504729C350494709A6A5A034B5A8243FBE2833393F3E2735B53CB128253EB33827312FA5584927AF3427871842293A16AAD84007040D750CC0DA627520F61A29E918E9282582EC4DCC04599E595C909897999F9308D58666915252624E625E722A2800104C84229CF6C5D6EA2881C23DBEB824B124152D898053474146623128B2C0AAF24A7393528B949082C95047A92027310F14F54A3A86B120F3D213734149282F2D331DCDC0EC5450BC9625E694A6229BA1949B58929C0149488604801238889253F3128B32F3215A204933BEAC189648C14A12CB52E3130B0AE2CB528B8A2129D750CF40CF00AC1FECC2DCC40288FEE4C4A2CCA4A4D4C43C845C712A38284D8C2C4D2CCDCC8D2C91B4156756818223373525B33417AC232D3F3D3E3F2DBE3CB1283E352F312907AC15A2A32C33B924BFA832BEA83407AC29BFB8243E39B3A4323E23B522B5383E1192E8E3733273334BC066814319C2D551328618925F94999E99179F949F575A8C64832158038A644E6A596A0E38B9A46780654B528B8A12B1E885188C2A0BD39C935F0ED65B9E9A5892915A84C35E545974BD25A9C91938342249A1EB2A2E492C2A89CFCDCF2BC950D2513234023BA3342FB3243E3325BE38B5B034352F3935BE3835B1C4303E332F2D31AFA408949E200101569792595C909358499C624C43138B72F341852092CD384CC4A212D3B8BCC4B2445074107620169598C6256682DC46D8300C75E8461991127AB814631A8A254CB0869E513C169598C66109131CC6615189691C46A8E0300C595D61696A696A7C416269716A0A24CB2AE92855D722D22534F7A5A4962466E6802A97EA9852030323A34443DD444308D30A2A04AEAA8A2A5105411529540442B9E4E766E6652627E62904A516E841C4742014A85286B0AC20948B3F84AE852A482C4A4D8488C0ECCC4C81F221144C03543DA6E55003A1F250173BE7A7A442F4A3D90B55565C9A94925996092A64919482EA9E5AB8CB0C75334783033938F246830339384A46830325388CA0196EB4EC30CA20B7280D2ED153F0CE2C29295648CC4B51F04B2DCB2C86842AB4DCC2284FBDFD20F2F0528B50790AD3003510A33C4593C7559EA22923A23CCD20B73C0D00775E14823293F3217E853A1D232C028220F24487054C03D4408CB04093C7151668CA880B0BF20AD350BD603D85B0CCA2F4CC3C05CF6202756D982789E101D3802B3CD0E47185079A32E2C283BCD27478A68D12B28AD2E1141690E66A4666516A7C5E6A45493CA40F8FD4580577A820C9DBCA109A5E4162B090334432013C4C84DF88E8582C6644C7420CC9492C86F6798B520BF28B4AC0CE80482566C6E7A6161727A6834769203DD462D06854627A516A6A6E6A5E497C7E0168D407AC07E2DEBCFCBCF8C4F4F4A2D46250F31322066DA5E6A7A541F850D724A72616A7A6814221332FBE0034980491862A4FAD48CE292DCE2C833675A19AF2F2E35341BDCCF8AAFC3CA80C547D691EB8979E0A6D6143D567E567E695C42726839C89623CBA6B32F340434F9041ACE28CC4A2CCBC7414F568CE818450765E7E72766A4A3C68840C29A8203DC2A2D4B2D4C49CF894CCA2D4E412E49084482766C6E7E7E554228D83E5E5E7814661A295E052A98925D0A108F8D80378D40B49537E5A1AB8F703194E8B4FCB2F4DCF28892FC9C82C860DDF45C7222928469182C669495162496A7A66727C41516A59667E6931A46B159F559C9F175F061AF3829A519C09323CB9149C2020DE800BC517A7A6E6C5833AFDE0E450AB041E7A82F051073A21A358398995E0F14D908AF892CA02D0700CAC07084ED4A06113E3F8CCBC94D40A251DA5A4CCA2928CF80C7481A2D4E2F8124C61D8400A74C014A239B338BEB428093CCC08118096F1F1A0BA116E054C105403C305413D39C8D8144427980FD5064A37A929B0D0CE2C8ECF4D2D020F8755A20CA9819B08A0F15CD06889928E1262BCC45047C9C2D8243935310D0694B08A9881D458C05429E92825E72716978006340C7494900A48251DA5802064C250C70034029761A85B028A4C505102A2A19D7E92ACB7B43087381232009C9957ACA443BCED4648FE87DA6E04F56A2AC4D8B4B43498E75145409E4F354F42D85E9E5A021DE33524D6F779205FC37C0F1DA380F9DE12C37E541190FD962648BE47D86FA0A384D67451D2510AF344261031001E4286B9013CB401768169AA092C62A1218021620612313680BA53494709E102431D252C8D6B251D256F3F6402EA8A445063151A13A018C148892966504BA04E31494613310389981A415529E928E58286FD1333F3C0890175C8444947C9C51F9940B8029E1A41AE80A6077068808C871A8ED7092648A141A613405683A20344439D004D9216A809C0D824194DC40C2462628A489269F945A9C525A485013C4D821C809A265360018C08035411503418A520E509721C004F9020072012A449728A294614A08A80AC37353440F81F254112910A40731390E2BF2831AF18D4FA884F2C2ECE4CCF03B52DD0A7C740991D5CBD40CA617050C1F988F90F9099A04AA138BE043455555A548936E5011A8E4E2D8218925C949A9259528C524E831283A112A4C404B18D406C84A9C9F9792545F939688622D54B500539A945A0464D25C42A84FBA2C165BD850572D842AC0115D1A07A003595A1C9A1141268724978CC4CC12D678992CE51CD4C866530701204C9416A7D903B93511223480E324A0F963341B70F491F4A2A02E94392432979407208335330DC822487C72D29186E41D287E11624393C6E49C5883F841F5231C213490E23FE90E430E20F490E23FE90E4502A4A509821E4D2F0844B9A317A1CC1FD9E6282DB0F292638DD09AAA0D0CD84B9C534D514A79966E64638E3D6CCDC08A71FCCCC8D70C6AD99B911CEB8353337C219B766E6C6D8F4210A80A4D2CC9C9478F044045A21006ED72295046035F0062CA4A083B4738B527313334133B4D0F97244F1806E4F41513EB833856615922DC525F945A929F105A08E0EA8E59D9D9A5A100F7664665EBA928E120A1F5260825BDBA876169724E6A580560B809BDEE8652F729909F607D8AB60A5B0A67B41625122787A3F393FB7A0B4243525BE28BFB404D4A8074D6497825C965C949A0892004DA982561340665133522B90CA5F90FFA1B665A456C467E695A4A297B55069B01390C301D4FD00D905B213DCAB057748C096A1FA156A00C423042C48CD4BCDAD84841AD842B0C1D979F9E579C89D0EB033A133F63A4A603508CB7594408DF4D4F8D2BC92CC1C583701622EC42568DE87D45EE0E1017008A34706D81D109D905A0CDAC9410A0BB0D7C0B1ACA30466833B35A0B522A9A525458939481E428B94A2D4E2D4A2B2D49478CCAA11143510B765E6A515251697149526979416A1AF51407606A8B705EA4B4293B98E52626611B89A87B9A7383511850F5AA992999609B21FD4A254D251828A8066F1A1A62022135C979A18209701A0B51B600CAD4D4D0C90733A5806B4BE03266B885CEE60CAE235D910B99CC0D48B6CAF11C84E1D031D2398BD28E51D865E94120F5316B9DCC694C5EB6694720F432FBC7301AAED31650D91CA764C59E452DAD058C75007B484C6D018E66363BCAE36C6EB6A941219D366E49006C9822C0677782D8C4D4C2CF0C6B0055E3F5920FB09643218C37C6481D74716787D648137ED58A0FB08D5DE647CF16081DC1A00EB03A53D989B2DF1868625DED0B0C41B1A967843C3126F6858E20D0D4BBCA16189DC12C3F42F727B0B53166F485A22B7B930F5E20DE744BCE19C881CCE8606263A463AA012C2D0C004164F8978C33A1139AC61590D9ED312F1867522725883738A8E818E21DC5EBC619D883734139143C4C4009CFF0D744CE03931096F9824218709466827E10D8F24E4F0C0D48B373C9290C3C3145A6C99C2C223095F7898E2AD3D4C0DF1F9C8D4109F8F4C0DF1F9C8D410BFABF0E5085343E456387AFC9B1AE28B615343E4963F7A389B1AE2CB4DA686F87293A92172DAC130196F196E8AB70C37C55B869BE22DC34DD1CA70686841D38629DE32DC146F196E8AD2FFC7F42F721C813212D866B8BDE871842A8B378E2CF0C69105DE38C2A85950ECC5A8595065F1E605BC358B29DE9AC5146FCD628AB76631C55BB398E2AD594C51464D3062D0123D8EC02A60316889378E2CF1C61146AD841ACEA8F908D2088395C0A6786B2553945A09EC5EA4968329DE1AC914A54602A558B07E987FF1D648A6283512581F8ABD78CBBA44BC655D226A3E829A0D7715DE384AC41B478978E328116F3E42A927A16E820C375A189B98E2AD254DF1D692A668B5245AECE3AD254D93F0D592A628B524A69BF1C55132DE5A32196F2D998CB7964CC65B4B26E3AD25930DF1A59C64945A12DDBFC9786BC964BCB56432DE5A32196F2D998CB7964C36C297DA938DF0A5E764BC356C32460D8B5CE624E3AD6193F1D6B0C968352C34A4A13934196F0D9B8CB7864DC65BC3A2CEE480CA2B541FA1970CA8B2F843125FC9908CB7864DC6A861C1E1010B0D8C1A1655165F0D9B8CB7864DC65BC326E3AD6193F1D6B0C968352C381CE1655D32460D0B9687FB176F7A46AB6151CBBA64BC356C32DE1A3619A386450D67D41AD600DC7383D5B0C9786BD864BC356C32DE1A3619AD8605BB091192786BD864BC356C7222DED21B6F0D9B8CB7864DC6DB5F4C46AB61C1718FE423BCF9086F0D9B8CB7864DC65BC326E3AD6193D16A58B458C05BC326E3AD6193F1D6B0C978FBA1C928B3745037214232196FC980328B87A9175F3F343919BDCD008E4358FE4D46EE591B5AEA18E81883861A2CE1F2C8E9CE083A5C001B214D4EC65B3F27E32D1B92D1CB6FB0BFE0F6E22DBF93F1A6BB647C2DBBE464F4B201C55E94F94B7050808204E6AA14BCB184B21400642A4A48A7E08D2594F94F4333501C80B019DC66E4783281C6036C240A75E507C8663086EBC51B4B29786329056F2CA5E08DA514BCB19482379652F0C6522ABE51AAE454BCB1948A6F4C2739156F2CA5A2E72594704E458E23B00C521F293915392761CAA2C6115A4D89325B8DA9176F1CA5E28DA354BC71948A378E5291E3C80854388012BC11BC7448C31B4B69786309654E1CC3C728B3E298B27863290D6F2CA5E18BA51413D45882DA0CCD67A8F3F1503978099F82B2740C53165F2CA598E08BA514137CB19462821C4B18F69AE2F511CA6A004CBDF8D25D8A295E1F99E275B319BE3229C50CAFC9167865F1B6B153F0B6B153305AC2E01081C53EDEB1A614B496305827226DE06D09A758E28941D354033C31689A6A8027244D530DF0849569AA019E54679A6A8027064D538DF0BA0A5F2FD834D5084FBA324DC5D747364D35C2EB6623FC6EC61BCEF0658C58E65D4D534DF09466A6A926E8750EA8A084F6474C534D90EB1C13D00CB48E810EB46E374D35C1539A99A69AE029CD4C534D904B3373508342C740C71C92624D53F19566A6A928AB8BA0E9159662D1D610A1CDC898A6A2AC3E42EBB99BA6E22BCD4C53F19566A6A9F84A33D354533C358E69AA29DE3882AF94C51ABFA6C87184111AA678E3C8146F1C9922C711A6C978F311BEF2D934D5146F3EC2573E9BA69AE2CD4728A537A8E207CD8C42EB7DD35453BCF9C80C6F1C99E18D2333F47C040E2F587A36C31B476678E3C80C6F1C99A1C6114AEBCC34D50C6F1CE1ABCB4C53CDF0C611BE9ACE34D50C6F1C99E12DEBCCF0C69139721C9943E75BE1E586396A1CA1858639721C81CB3950B9038B2373BC71648E378ECCF1C691396A1C815306A2BCC2D727304DC5D772374D4559470A3517C964BC352CBEF6B5692ABEF6B5692A4AFB1ADDDE34BC25521A4ABBCE10140D600C5D43609A86527280EA1C90F9B03A270D6FC99186B7E448C397FBCDCC0D905316C84E3086A40E337303D49405968385B499B90172CA82CA21C9E2495966E6F8D69F99991BE0495966E6F856A79999E36B7F9999E36B7F99991BE0C9FD66E6F85A6766E6F85A6766E6F85A6766E6067872BF9939BEB92033737C734166E6F8E682CCCCF1CD0599991BE2C9FD66E6F856F29999E39B473233C7379F63668E6F3EC7CC1CDF7C0EDA9A688C346984373DE35B4168666E84373DA3ACA9C6B417393D835A67A0912CE87A19B475D520BDA0A201DA1A3533C7D772071DEA847B5D9B9939BE96BB9939BE96BB9939BE96BB9939BE96BB99B911DEF48C6FC5A499B931DE3832462E730C41551D28B00CA1E5A89939BE159366E6F8564CA2AD6107C50318C3CA4263F4FA0CD4C682C712BEDE8899394A6F046364C6CC1CA34F01F214C26CE4D4037613621CCBCC1CAD4F010A12789FC2CC1C5F4BD8CC1CA5250C1E6D06196F081D6D3633C7D7363433C7D7363433C7D7363433C7D7363433C7D7363433C7D7363433476B1B823C6480A895F0B50DCDCCF1B50DCDCCF1B50DCDCCF1B50DCDCCF1B50DCDCCF1B50DCDCCF1B50DCDCC51DA8650DF22FC8BD63684CAC3D2344ADB102A87A417B9C403B53A41291EDAEA3433C7D7363433C7D7363433C7D7363433C7371F68668E6F3ED0CC1CDF7CA09939BEF94033737CF38166E6F8E603CDCCF1CD079A99E35BF962668E6F5ECECC1CDFBC9C9939BEF93133731CF363B04D0925F169A989A0DD08F1F965A945459929A9E8DB2690F625142416810E2F401241DB2F8EB4533CB3381EBA6901B467BB1874D81D68C7028453549A94043E4730B3381EBA51213505693B47B49285998989A159A23162932468513A4A9302B18D1B5C54C20B44B0CE24580710B22BDA84589DC646866876A254374A88AD9AA0BC02B6189C93CC4C4C8C8D4C0C519D8BAA15BEEB1CAC0BD9B9C6462646F874222CC5A69548F762D16A8AB4071514BCA8EE2DC849046F53C7AA11DAE480862EAA46BCCE35C51B46F8EC84350AB0DA894F23DEB08569040D8981A21452E582A3133EFC44B28D487B9B31C3155F3A3035273B1DC0BB97585D8B3F4E607D1EAC5A612184251DC0A775B16AC467A759721A9A4F91DB56F8B259A2A1015AB245A90EF0940A209DA8E91655271EF7261A1AA0A52254ADB8E314A4937C4B4D500309D5529C11936808EF5B432386788D684997048DF87C89702A3415C10ACD4443033372FD084B3124FB112D9311EF47D8E81E561B51D200D89B489E4CC5E749149D288550A2217C5C00AB9D78932CF21103A06208D59FF82C850F3760B51445279A47E143118475A279143E4C8155277E8F929B4DE0C31B58ED44245AB053A1AD62331393444343BCD904BF63615D3992ED2432A3806304C5B1E466144372338A11DE121A4FB8C2F777921A384668CD0AD4B48ECF46B46605F11AF15608B01345A091811C1DF0312692FD88D6D223DEA948C7EF601604F80207AD154DBC8D96E49677F07968ACA18337671925E2B3149F37D1DA3FC47B13E90C19CC80C5EFD8647C8EC5977C52F069C4E74BD8EC13D690C5A7116FE585CFA9686D3CA2C3D598DCF2033EAE48AA1F8DC92D3FE0639524DB88B7FCC0131DF0CE16C936925B7E18935B7E18935B7E18E32D3FF0662C63D8E41FC9C1436EF1614C6EF1614C7EF1011F3EC3EA4B94161AB8F182688A5AE0CD5B788316BEDB05ABA578922C7C230C568DF8EDC49B4D086825AE4B020E20E41ADA82DCF6247C5B0E567FE20B20BCED49BC1AC9F52391AD49CCC021B73569416E6BD2026F55892F70F0F6D7F069C45BC7E24F74E4D6B216786B597C8E85CDB4919CE8F056CF787D09DF5345AA9D96E4662D4B7273087CA315C94E25378758929BD013C96D8424925B41C37729911A3889782B683CA915BEF389641BC9AD9EE1BBA948B6116FF58CCF8F788B0FBC1AC92CCD13F166653C3626919BE492F03626F1740A92C84DABE8533A44F72692C84DAB49E4362593C84DAB49789B92F84295CCB46A6C861E1DC833BEA01BD1A07340D0810C783BD2183E8D0ECB56281AF1D51EC6F05974AC5A91532BD856B89DA6F02527308DB0B134D0026124C7A2375A52311ABDB03A13AC119F6353311ABD2468451F5B42D18AA7919E6A81DEEA45D189DFBDB0E531B03042D18A1CB8E05082076EAA057A8E46D188D7B5E8953A8A4E7C56C2969761752BEEE49E6A81DE1AC0612338FD2035ED53E15BE3B1DA88CFA9E8AD011C36820315C546F4F632D11AD19B11446B446FF6A268C41B91E86D501274A2D55C283AF126584BF40E29295AF1D98A2736E127B6614D06F882C8126FCEC46725B9F9D292EC7C89D1D84609597C6EC59B2FF16924325F62E4128C563AD14E2537976034B689B511A3B18DA2115FDA49446F16A0E8C49B49301AB1C46BC568E2A168C553C86234F15034E24905184D3CE23592999F319A782836E20D598C461E095AF1C627BE00426FE6A1D8892F4AD09B79281A71DA98640A5FA8092DF0509685E16E3925999AA1E52F548D8890C5583F93648ADE42C4A515544983307CE94D92297A0B119F567059026BC624999AA1D561A46845EB4511ABD5D4D012BE080F12BEA8C705222D6701FB1369ED97A985097C852D542B7C1011DC36859727E8016C6A61093FFB00A613D65F01EB448E1BA866682881B4A2265D53D4C3F3610909AA0DDE9C31B548445B54600ABF57056C27926BA17AE156A6A2959BA628A7F6200511283EC1C104D36A6960803A02680A1F7E025B8AC7A39629C6A8F5B529CA293588C5429896A6A2D5F4A6287B7EE15906EA4D441059A626A36652348DB88328D1D818B5218D7A3C1C4A1081030861699291119A3F514E5CC1AF156DD20CF5383414AD50CF422326D9C2D002B5558C7AE2155EAD96F0238E208917F56829FC5AD1AA6E34ADB8126FB245227C3304CC4E58394C201D255B9AA13B17CEC7D08A1A35C9961616A8632CA8C737E1F3A965A2296AAC26A3EC59C7AF351975100A8F567407A79AA0C52A6ACAC79DDD922D534D51CB9564A2B5262625A3F60350CF3942CEA968EE4D3681EFBC81462BCAF93AF84229D9D40835AF26A31CBE83A415642708C3EAA8E46453B4595134ADB05408D68454E08334A28E47A169C455FB8335A2348FD034E2B111F9FE25F0352328E326F01209E4561046F2247C433A2C685174229202581BAA374DD09202BEA00515BFC8B6C2F225565BF178D41CB500450B213C410BDFCA80D546BCFE84EF7320432B5A46430D227CCE451D5440F3279E0082D7F3581D0BD3088A0E708CC24AFA64D324B49208D5A9308D604DA8C9005E11E1B5119B46BC7189CF46BCA18A572399F92B09B5914C747498C1F7CFC2020716AFE05A05E65468B50BAFEE9393CDD0DAD6C9C9281AF1A5573333D4562E9A5694C200940EE0D932C500DEEC82BA16E5642EB4C2125D2BEAE84732AA5698473152418A01DA641A9A4614D78275C3526C8A11DAB84932CA596048AE05B91455AB09DA32C46494A3C0E04D3FB026E4C49E626284966649D0889AF45035E289CF141323D43117121C0B2BCB61D1091BF501273E543BC17E8587AD89115A1643752EEEE8343142CB29C46B445D4A44822FD1EA12541B7196B1292646A89D0E126C441D7F45D388926441690F91C14C8CD0DA6CA86EC517ACA8AB0ED0AC448D4A743B51FBCB685AF1D9091B7B2022F9A0DB89560411EB4F945BF3400D19D4BBF6F0F9D3D410AD0243D58ADB9F881B0760FE84651B7036C1139DA6681B88D06E0644B816A37C4F31B5404F09289622B482F3257219049AEA4259209A8C725606723B1A6A2D2C57A75AC0C73BA03E45D589B014AA11511FA5220E3D826985250E0281949A6A8296CD508ED8402AA6317D8A38B508ABA538A33435D5042D7451EDC4AB11B598265E232C3CB03A1511B4D87C89965950EDC49DFE5253CDD07A54A83A71167DA9A966683D56E235A26532548D780216BE551C6BF8E0D3883A3B924CBC8D68DD13548D7802C71C6FE0E08B0FF84E6CAC9EC49B08CC51A7E9D1BC49402B9969D61CAD9F8A1A4278E2C41C360E89D59FF834E28D13BC418B56CBA3BA15397CA0390C5EEAA15C8E0CAA53706B85967B10ADA023E4E05BBEC11E058940831AB5D403D57E606BE13A8DCD504A3DB403E770977A2085662885174804D9521CA10B52063F6200E65A94151BB84217AC13A5080289205B891CBAE841646C8ED252C4AD15338CCC507711A11D9D87A8C8C0218BA80241EA507703814470BB176431B40906526884529E804490B5E2092433D4ED27E83A7114282065A803492011642B514317CDB5A80BECF16B0587133C059AA1AE93C7AF15D5D64463947A05EDE441D48841B5341175A8195D273EAF26A2EED0C0A7156C27AC71025288BA470324426C0027A2AEED47D78A273924A1F6D0D10E6044041234C3203937C90CA5DCC5A313AA1716A7A629F08382A0391CE55040A45205AA1161A9690A6AD7C33415552B6E8F9AA618A1150EA83A51E3141C3508F7A2979FB8B482D21F8A56333373B4348872E60B9EE0353343AD854D53517522DC8B61A9B901EA38AA692ACAC12B084BC14E452E91403AA1490E1A33A83A119662D38A961C7069C588547303F881A1586DC55955981BA036CA49F2285AED84CBB5D83C8AD28945B7147F18A1A541545B51522FD862581234373443AB9FE0A903BD0A07EB43E4187343D4B59AA6A9A83A11CEC54C4746A863A2A6A92887F0E01A5F324D33B5401D5F0289409315D8B5083BA18E853B17AC15AA149216508F23442A1BB06945196142B715573202D909EBB562B513579508D2081BCEC4AA11253E41C10BABBF413A51863348712B4A0F0D5D231EB71AA3A6209C010B72283870A1892FCDD42211B51588A6159F371351B3199A4E3C519288377CF05A899AC7D0ACC497F62C510F9A413BEA126FDAB3443D2F065D2BEE68B1841F2D0C4B42B04E09C1AC62698ADA06443D991367310FBA391D7E4F30D852900834D3A1598A9616400A4D5082172442B456F83D26586D45240670EA839509201B9251BAB22011643B712506903AF8E52858AD444D0C606B21891EAC1525058244902DCD05DD5F9D9899A704BD500376709B194821EAA131201164ADA8B68282185A2E80CE57849FE90C7330AC8401C70CDCAB205D28EE3536B240E9949A99C3F7DF8275225B0AD688085F63230B94D9657C5AA195372C948C8D2C513AFCE85A11710A72305218813442C304EA5154E7E2095E63234B9496062976C2F216563BF139166F00E1C8DD2087A5A04CB48044A0BE06470A1E1BE143CD589D8A1C9B18219B8252D09362272CAD916CA799115A6641398212A9E40439169CFCE029C80C7E2E3BCC56982BC04184F02986561343D49E37DAE19548B6826D443474410A51A7CE4022C8118333464D0C51FBECE81A11CE859C6E8994E4415AA176407D8A72D6A6123E3B51862BD1ED84170A206F8230BC383131441D26C0AB1314BEC83AD1522EAA6371A65C1343D4552EE856E2F3254AF30D5D233E1B519A6FE81AF114252686A81384E85AF13916964AB1C6257E3B51E61649B113AD84478D12E4A4078E4B44096F62883A49488A9D289384A4684469F991A491DC5C825606A1060FFE2841695493E258B4D610AA9D78D20FEA8818BA8D28591A1C99B0F2D2C40475271CDA89BC48851E481B6A6960867A221DDA81BC485AC1DA50CA4B33F8E9EBB0F40E4BFFE0521A77E63433406BBBA11C028CD48784DA09F7A719FC4477AC36A2A676B06624AD28AB3848F327CA003DBA563CF16266809EFC504208B74E5353F4BA08E5AC637CD1626A0A3F261C1A48A4684559A98076C23252C480D2115235666A8ABA3A155D634A6A716A51099666B1A9297A2184EA589C69C8D41475D00FDD467C1AD1E284781BD1F235D11AE1A76B931E212668352EAA9D78C2157E2637563BF1048F095A8D8B6A236A160327035816333585DF1E84D54E7C8E45ABFD50EDC4E758B49A085523BEFC65823715E0D7895A17A1DA893780506725D1D32C3E4BCDD13A1B445B6A6E8CBA47C3CC1CE5CE14A4920414992865A6B9B119CA6002BA569CF1626E8C3ACF8CAE11B747413A514317D5B57875A2F53A49D189CF4EE4188536E06149DEDCD81CADF94582A568950AAA4E644B4111032A6C41E75E2766C6E7A6E6E617552A59552B25E7E794E6E6152B5945838AE6CAD4A2F8CC14251DA5ECD44A251DA5E4FCBC92D4BC12251DA592CCD4229040516A62496A4A7C4969519E928E526A454166516A318C5B949A5C5A549499971E9F9957925A549698A3A4A394975A51125F5294999E9E5A04539893580C1743985692985E8C740836D4A9C98939394989C9D9F1C5A549C5C94599052599F920F7A2381DECE6829C44B8FB53CB402775975416A42AE92815241625E6162BE928418D4882D919ABA354945F0EF23CCCB2FCDCA4C492F8E2CCBCE4D4F8E4FCBCE2D29C924490857882AA342FB30414681886E5E41717C7831D524C9A89A0D08DCF2BCD4D02877959667249666E3CCC1A1D25A800C4BBA048492C2D0679333B3327071C7FC5F159C5F9796841599C99921A5F5C9298978C71C479716A22D8073A4A25F9E5894529A0C3CAA102100D4A3A4A45A989203375944A0B5290934049516931388164809206363B014B4C2F4A4DCD4DCD2B413F591D2E010A3D1D25842B92416360A94505894525484EC9CECC03A5CC92D422705C56E5E7A5C6671843BCAAA394980E3AAD1B597D7109483F282C4129350F9E688B4B124B4A41A9019448C1891B97DF525293338B33F341291DC68C87AB858B806D408EFC5A00');
