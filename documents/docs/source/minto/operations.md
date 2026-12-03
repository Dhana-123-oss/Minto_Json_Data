# Minto operations

Customers browse products, manage a server-side cart, check out, view orders, and track delivery. Pickers move orders through `Picking`, `Picked`, and `Packed`. Riders accept assignments, verify pickup, move orders to `OutForDelivery`, and complete delivery. Admins can access operational queues and summary data.

## Rider QR handoff

The rider flow uses two separate QR codes because they authorize different steps:

1. The store manager screen continuously displays a short lived allocation QR. An online, KYC approved rider scans it to request the next ready order assigned to that branch. The API rejects a closed store, an expired or already used QR, an unavailable order, and a rider who already has an active delivery. The store QR refreshes after the one-time token is consumed.
2. The rider reviews and accepts the assigned delivery. The picker screen then displays the order pickup QR for printing and attaching to that package.
3. At the store, the assigned rider scans the package QR. The API checks the order ID, rider assignment, accepted state, and pickup credential before recording handoff and moving the order to `OutForDelivery`.
4. At delivery, the rider records location as needed, submits proof, and supplies a customer OTP only for open-box orders. Payment and delivery-proof rules remain enforced by the order transition API.

The allocation MVP selects the earliest deadline order (then oldest ready order) at the scanned store and enforces one active delivery per rider. It does not rank partners by live distance or vehicle compatibility: the current model has no rider location before allocation, no customer coordinates on each order, and no per-order vehicle requirements. Those inputs need to be added before claiming the configurable location, vehicle, distance, SLA, and rider-queue engine shown in the product concept.

Development accounts use password `Minto@123`: `customer@minto.local`, `picker@minto.local`, `rider@minto.local`, and `admin@minto.local`.
