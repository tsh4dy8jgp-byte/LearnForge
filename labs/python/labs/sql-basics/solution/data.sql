INSERT INTO station VALUES (1, 'Main Station', 'Graz'), (2, 'University', 'Graz'), (3, 'Harbour', 'Linz'), (4, 'Old Mill', 'Linz');
INSERT INTO bike VALUES (1, 'City', 1), (2, 'City', 1), (3, 'Cargo', 2), (4, 'Electric', 3), (5, 'Electric', NULL);
INSERT INTO customer VALUES (1, 'Ana', 'Graz'), (2, 'Ben', 'Linz'), (3, 'Cem', NULL), (4, 'Dora', 'Graz'), (5, 'Emil', 'Graz');
INSERT INTO ride VALUES
  (1, 1, 1, 1, '2026-03-01 08:15', 12, 150), (2, 1, 3, 2, '2026-03-01 17:40', 35, 400), (3, 2, 4, 3, '2026-03-02 09:05', 8, 250),
  (4, 2, 4, 3, '2026-03-02 09:30', 61, 900), (5, 3, 2, 1, '2026-03-02 12:00', 20, 200), (6, 1, 1, 1, '2026-03-03 08:20', 11, 150),
  (7, 5, 5, 1, '2026-03-03 18:00', 45, 700), (8, 5, 5, 2, '2026-04-01 18:00', 45, 700);
