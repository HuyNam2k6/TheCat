# Figma Design Notes — Ottershi: Sushi Emergency

Ảnh gốc đã lưu local tại:
- `Docs/References/figma_1_moodboard_colors.jpg` (Moodboard quầy băng chuyền & bảng màu COLOR SUSHI)
- `Docs/References/figma_2_otty_character_skins.jpg` (Nhân vật chính Otty: 6 biểu cảm + 4 skin/biến thể)

---

## 1. Moodboard Không Gian & Bảng Màu (`COLOR SUSHI`)
### Không gian bàn chơi (theo ảnh 1)
- Quầy sushi băng chuyền Nhật Bản (Kaiten-zushi): mặt bàn gỗ ấm sáng, rãnh băng chuyền kim loại xám chạy ngang mặt quầy, màn hình tablet gọi món (Order Board) gắn phía trên băng chuyền, khay đũa/lọ nước tương trang trí góc bàn.

### Bảng màu chuẩn (7 mã Hex bắt buộc áp vào UI & Scene)
- **Dark Teal / Ocean Blue (`#006B7B`)**: nền header, khung chính HUD, viền đậm phong cách biển/Nhật.
- **Slate Gray (`#5A656B`)**: rãnh kim loại băng chuyền, nền phụ, trạng thái khóa (locked/disabled).
- **Warm Taupe / Stone (`#CDCBBE`)**: nền mặt bàn quầy gỗ sáng / nền card Order / popup giấy ấm.
- **Bright Turquoise / Cyan (`#00B6CC`)**: thanh Hygiene / nút hành động phụ / hiệu ứng Freeze & highlight tích cực.
- **Pale Peach / Salmon Flesh (`#FAB68F`)**: nền ấm phụ, badge sao, highlight nhẹ cho slot Bàn Order.
- **Vibrant Orange / Masago (`#F06A26`)**: nút CTA chính (Play, Shop, Booster), thanh Combo / Frenzy, cảnh báo tốc độ.
- **Deep Maroon / Dark Red-Brown (`#752317`)**: cảnh báo nguy hiểm (Bom 8s, viền đỏ Kính Lúp soi lỗi, phạt Hygiene, Boss phase).

---

## 2. Nhân Vật Chính Otty — Biểu Cảm & Skin (theo ảnh 2)
### 6 Biểu cảm đầu bếp sushi (băng đô `す寿司`, áo bếp trắng, tạp dề sóng xanh, cầm muôi gỗ)
Map trực tiếp vào state gameplay trên HUD:
1. **Neutral / Bình thường**: trạng thái đứng bếp mặc định (`Playing`).
2. **Happy / Cười tít mắt**: trả xong 1 Order chuẩn hoặc lọc rác chính xác liên tiếp.
3. **Excited / Phấn khích lấp lánh (liếm mép, vẫy đuôi)**: đạt mốc Combo lớn (`×10`, `×20`, `×30`) hoặc vào `Frenzy Mode`.
4. **Surprised / Ngạc nhiên há miệng**: khi băng chuyền đổi chiều, chuyển làn (`LaneShift`/`Crossover`), hoặc Boss xuất hiện.
5. **Sweating / Đổ mồ hôi căng thẳng**: khi có Bom hẹn giờ trên băng, tốc độ cao (`<= 1.2s/đĩa`), vùng `Fog`, hoặc Hygiene xuống thấp.
6. **Crying / Khóc ròng**: khi nổ Bom, khách ăn phải dị vật Hazard, Swipe Miss liên tục, hoặc thua màn (`Result Lose`).

### 4 Skin / Trang phục phụ của Otty (hệ thống Skin trong Shop / Hồ sơ)
1. **Banana Otty**: trang phục quả chuối vàng.
2. **Rainbow Unicorn Otty**: trang phục kỳ lân pastel cầu vồng.
3. **Locked / Monochrome Unicorn Otty**: bản xám (dùng làm trạng thái chưa mở khóa hoặc skin xám).
4. **Chef Hat Otty**: đội mũ đầu bếp trắng phồng, cầm phới đánh trứng.

*Ghi chú asset*: `Assets/Art/Sprites/` hiện có 35 `.png` (`Guest`, `shushingon`, `shushimoc`, `Thungrac`, `Plate`, `KhungOrder`). Code UI & `OttyCharacterView` cần thiết kế sẵn data slot cho 6 biểu cảm + 4 skin (dùng placeholder sạch nếu chưa cắt lẻ PNG của Otty vào `Assets/Art/Sprites/`).
