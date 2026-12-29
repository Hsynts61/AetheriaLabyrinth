---
name: ac2-movement-and-feel
description: Reference game-feel, 3-tier locomotion (Low-Profile Walk, Run, High-Profile Sprint + Vault Dodge), articulated cloak/limb animation curves, Eagle Vision sense mode, and Yellow-to-Red guard awareness patterns deconstructed from Assassin's Creed II for Unity 3D action-stealth games.
---
# Assassin's Creed II — Movement, Animation & Stealth Feel Standard

Bu skill, **Assassin's Creed II** referans alınarak Aetheria projesine uygulanan hareket, animasyon, kamera, Kartal Görüşü ve muhafız farkındalığı standartlarını belgeler.

## 1. 3 Kademeli Ağırlıklı Hareket (`PlayerController.cs`)
- **Low-Profile Yürüyüş (`CTRL`):** `2.5 m/s`, sessiz adımlar, dik duruş, düşman algılama menzilini **%40 azaltır**.
- **Normal Koşu (`WASD`):** `5.4 m/s`, ağırlıklı ivmelenme ve duruş, `9.5°` öne eğim.
- **High-Profile Sprint (`SHIFT`):** `8.0 m/s`, `18°` agresif koşu eğimi, hızlı adım ritmi (`1.45x`), dinamik pelerin dalgalanması, **dinamik kamera FOV artışı (`46° → 54°`)**, düşman algılama menzili **+%30**.
- **Akrobatik Vault / Takla Dodge (`SPACE`):** Girdi tamponlamalı (`0.14s`), hasarsız (`0.22s`), eklemli 3D karakterde 360° akrobatik takla.

## 2. Kartal Görüşü (`E` veya `V` — `EagleVisionController.cs`)
- Dünyayı çivit-mavi taktik atmosfere çevirir ve kamera FOV'unu odaklar (`42°`).
- **Altın:** Rün Anahtarları, Çıkış Portalı, Aether Parçaları.
- **Kızıl:** Gölge Bekçileri ve Zemin Tuzakları.
- **Turkuaz:** Lira.

## 3. Muhafız Farkındalığı (`EnemyAI.cs`)
- **Devriye → Sarı Şüpheli (Araştırma) → Kızıl Alarm (Kovalamaca)** aşamalı tespit sistemi ve düşman başı üstü 3D farkındalık işareti.
