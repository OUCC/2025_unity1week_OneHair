Stage1 装飾素材（透過PNG / RGBA）
山3・岩4・草3・雲3 = 13点
既存のグラデーション背景は維持する。

Unity:
Texture Type: Sprite (2D and UI) / Sprite Mode: Single
Alpha Is Transparency: On、Filter Mode: Bilinear
圧縮は見た目を確認して選択。PPUは既存プロジェクトに合わせる。
山は背景、雲は遠景。岩・草はPivotをBottom Centerに設定。
山や雲の表示順は地形より後ろ。岩・草にはColliderを付けない。
岩は荒地にも配置可。緑の草は草地のみに配置。
草の有無はゲーム判定として使わず、既存の地形判定を維持する。
地面の小物は手動/意図的に配置。乱数による自動配置は行わない。
背景素材は横並びで使える独立スプライト（完全シームレスではない）。
Unity内での表示とサイズは未検証。
