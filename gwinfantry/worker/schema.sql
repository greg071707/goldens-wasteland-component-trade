-- Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
-- D1 database "gw-command" for the gw-command worker.
CREATE TABLE IF NOT EXISTS links   (code TEXT PRIMARY KEY, steam TEXT NOT NULL, name TEXT, exp INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS tokens  (hash TEXT PRIMARY KEY, steam TEXT NOT NULL, name TEXT, created INTEGER NOT NULL);
CREATE INDEX IF NOT EXISTS tokens_steam ON tokens (steam);
CREATE TABLE IF NOT EXISTS viewers (steam TEXT PRIMARY KEY, seen INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS states  (steam TEXT PRIMARY KEY, t INTEGER NOT NULL, body TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS grids   (id TEXT PRIMARY KEY, key TEXT, size REAL, t INTEGER NOT NULL, body TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS orders  (id INTEGER PRIMARY KEY AUTOINCREMENT, steam TEXT NOT NULL, t INTEGER NOT NULL, body TEXT NOT NULL);
CREATE INDEX IF NOT EXISTS orders_steam ON orders (steam);
