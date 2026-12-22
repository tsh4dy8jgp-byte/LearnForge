# The check runs this file with bash in an empty folder. It stops at the first command that fails.
set -e

# 1. A repository called shop with the branch main.
git init -b main shop
cd shop
git config user.name "Learner"
git config user.email "learner@example.com"

# lab:begin 2. Create README.md with the line "Open from 9 to 17" and commit it with the message: Add readme
echo "Open from 9 to 17" > README.md
git add README.md
git commit -m "Add readme"
# lab:end

# lab:begin 3. Create .gitignore with the lines *.log, .env and .venv/ and commit it.
printf '*.log\n.env\n.venv/\n' > .gitignore
git add .gitignore
git commit -m "Ignore logs, secrets and the environment"
# lab:end

# lab:begin 4. On a new branch prices, commit prices.csv. Then merge it into main with --no-ff and a message.
git switch -c prices
echo "tea,3.50" > prices.csv
git add prices.csv
git commit -m "Add price list"
git switch main
git merge --no-ff -m "Merge prices" prices
# lab:end

# lab:begin 5. Change the same line of README.md on a branch hours and on main. Merge, and solve the conflict with "Open from 8 to 18".
git switch -c hours
echo "Open from 8 to 16" > README.md
git commit -am "Open earlier"
git switch main
echo "Open from 9 to 18" > README.md
git commit -am "Close later"
# A merge with a conflict ends with an error, which set -e would treat as a reason to stop.
git merge hours || true
echo "Open from 8 to 18" > README.md
git add README.md
git commit -m "Merge hours"
# lab:end

# lab:begin 6. Commit a file oops.txt, then undo that commit with git revert --no-edit.
echo "oops" > oops.txt
git add oops.txt
git commit -m "Add notes"
git revert --no-edit HEAD
# lab:end

# lab:begin 7. Add an annotated tag v1.0.0 with a message.
git tag -a v1.0.0 -m "First release"
# lab:end
