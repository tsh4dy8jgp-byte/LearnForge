"""Three items on a receipt. All prices are in cents, so every number is whole."""

bread = 280
milk = 115
apples = 340
paid = 1000

# lab:begin Work out total and change from the names above.
# lab:give total = 0
# lab:give change = 0
total = bread + milk + apples
change = paid - total
# lab:end

print("Total:", total)
print("Change:", change)
