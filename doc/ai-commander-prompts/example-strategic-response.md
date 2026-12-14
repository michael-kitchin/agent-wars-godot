# Example Strategic Response

One strategic reply, formatted for reading. It answers the consultation in [example-strategic-prompt.md](example-strategic-prompt.md). It is the model's last message of that consultation, as the scripted model server of the reference's exporter wrote it. It is test data and not a real completion, and it holds mistakes on purpose, so that the reply reader has something to drop.

The reference's own reading of this reply gave 3 dropped rows and 1 held row. The reasons were:

- assign_order a3-n1: Patrol waypoint 2 is impassable for naval on the operational map.
- disembark a3-n1: unit is not embarked
- production raise_mercenaries @ RE: Not enough credits.

The held row was `I Fleet -> 81bc7ffffffffff: already arrived`.

This file shows the shape the prompt asks for. [assembly-contract.md](assembly-contract.md), section 6, lists the fields, and [consultation-flow.md](consultation-flow.md) says how a reply is read.

## Reply

````markdown
{
  "strategy": "Turn 1: take R7 and hold R7.",
  "propaganda": "Day 1. Our lines hold.",
  "orders": [
    {
      "action": "assign_order",
      "unitId": "a3-i1",
      "order": {
        "type": "march",
        "destination": "RE",
        "engageEnRoute": true,
        "avoidEnemies": false
      }
    },
    {
      "action": "assign_order",
      "unitId": "a3-t2",
      "order": {
        "type": "march",
        "destination": "D4"
      }
    },
    {
      "action": "assign_order",
      "unitId": "a3-n1",
      "order": {
        "type": "patrol",
        "waypoints": [
          "OT",
          "C5"
        ]
      }
    },
    {
      "action": "explicit_move",
      "unitId": "a3-n1",
      "destination": "SG"
    },
    {
      "action": "disembark",
      "unitId": "a3-n1",
      "destination": "SK",
      "navalUnitId": "a3-a1"
    }
  ],
  "airStrikes": [],
  "ferryOrders": [],
  "airDrops": [],
  "missileLaunches": [],
  "callbacks": [
    "turns(2)"
  ],
  "memoryUpdates": [
    {
      "action": "write",
      "key": "note_1",
      "content": "Seen.",
      "tier": "stored"
    }
  ],
  "productionOrders": [
    {
      "action": "set_build_queue",
      "hex": "P4",
      "unitType": "armor",
      "count": 1
    },
    {
      "action": "set_build_queue",
      "hex": "PU",
      "unitType": "infantry",
      "count": 3
    },
    {
      "action": "set_build_queue",
      "hex": "R7",
      "unitType": "fortification",
      "count": 3
    },
    {
      "action": "raise_mercenaries",
      "hex": "RE",
      "unitType": "armor",
      "count": 1
    }
  ],
  "operations": [],
  "posture": "overland"
}
````
