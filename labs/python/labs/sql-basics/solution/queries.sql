-- Write one query below each comment and keep the comments: the check finds your queries by their numbers.
-- The columns and their order matter, their names do not.

-- 1. name and city of all stations, by city, then by name
-- lab:begin
SELECT name, city FROM station ORDER BY city, name;
-- lab:end

-- 2. id and minutes of rides longer than 30 minutes, longest first, equal ones by id
-- lab:begin
SELECT id, minutes FROM ride WHERE minutes > 30 ORDER BY minutes DESC, id;
-- lab:end

-- 3. name of customers whose city is unknown
-- lab:begin
SELECT name FROM customer WHERE city IS NULL;
-- lab:end

-- 4. day (2026-03-01) and number of rides for each day, by day
-- lab:begin substr(started, 1, 10) or date(started)
SELECT date(started) AS day, COUNT(*) FROM ride GROUP BY day ORDER BY day;
-- lab:end

-- 5. id of each ride with the name of the customer and the model of the bike, by id
-- lab:begin
SELECT r.id, c.name, b.model FROM ride r JOIN customer c ON c.id = r.customer_id JOIN bike b ON b.id = r.bike_id ORDER BY r.id;
-- lab:end

-- 6. name of every customer and the number of rides, also 0, by name
-- lab:begin
SELECT c.name, COUNT(r.id) FROM customer c LEFT JOIN ride r ON r.customer_id = c.id GROUP BY c.id, c.name ORDER BY c.name;
-- lab:end

-- 7. name of every station and the cents earned by rides that started there in March 2026, also 0, by name
-- lab:begin Where does the condition on the month belong, so that all stations stay?
SELECT s.name, COALESCE(SUM(r.cents), 0) FROM station s
LEFT JOIN ride r ON r.start_station_id = s.id AND r.started LIKE '2026-03-%'
GROUP BY s.id, s.name ORDER BY s.name;
-- lab:end

-- 8. model and average minutes, only for models with at least 2 rides, by model
-- lab:begin
SELECT b.model, AVG(r.minutes) FROM ride r JOIN bike b ON b.id = r.bike_id GROUP BY b.model HAVING COUNT(*) >= 2 ORDER BY b.model;
-- lab:end

-- 9. name of customers who never used a bike of the model Electric, by name
-- lab:begin NOT EXISTS
SELECT c.name FROM customer c WHERE NOT EXISTS (
  SELECT 1 FROM ride r JOIN bike b ON b.id = r.bike_id WHERE r.customer_id = c.id AND b.model = 'Electric'
) ORDER BY c.name;
-- lab:end

-- 10. name and total cents of customers who paid more than the average paying customer, by name
-- lab:begin WITH totals AS (...)
WITH totals AS (SELECT customer_id, SUM(cents) AS cents FROM ride GROUP BY customer_id)
SELECT c.name, t.cents FROM totals t JOIN customer c ON c.id = t.customer_id WHERE t.cents > (SELECT AVG(cents) FROM totals) ORDER BY c.name;
-- lab:end

-- 11. for each customer with rides: name, and id of the longest ride (equal lengths: smallest id), by name
-- lab:begin ROW_NUMBER() OVER (PARTITION BY ... ORDER BY ...)
SELECT name, id FROM (
  SELECT c.name, r.id, ROW_NUMBER() OVER (PARTITION BY c.id ORDER BY r.minutes DESC, r.id) AS n
  FROM ride r JOIN customer c ON c.id = r.customer_id
) WHERE n = 1 ORDER BY name;
-- lab:end

-- 12. day, cents of the day, and cents of all days up to that day, by day
-- lab:begin First the sum for each day with WITH, then SUM(...) OVER (ORDER BY day)
WITH days AS (SELECT date(started) AS day, SUM(cents) AS cents FROM ride GROUP BY date(started))
SELECT day, cents, SUM(cents) OVER (ORDER BY day) FROM days ORDER BY day;
-- lab:end
