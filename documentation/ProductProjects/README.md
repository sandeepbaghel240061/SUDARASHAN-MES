# Product projects: one product from end to end

A product project sets up everything one product needs and lets you run an order through it.
Open **Production → Product projects** (`/product-projects`) in the portal.

## What one project creates
| Step | Created by | Where to see it |
|---|---|---|
| Finished-good material (serialized or not) and component materials | Master data | Master data → Materials |
| Product | Master data | Master data → Products |
| BOM revision A, released | Engineering | Engineering → BOMs |
| Routing revision A with operations at one work center, released | Engineering | Engineering → Routings |
| Serial number scheme (serialized products) | Serialization | Production → Serial number schemes |

BOM and routing are released at once. Normally a second person must approve (segregation of duties); the generator
is recorded as the approver and the audit trail names the real user. Only users who may approve engineering data
(permission `engineering.approve`) can create a project.

## Run a sample order
The button runs one order through the product:
1. create the order and release it on the production line (one order, one line),
2. generate the unit serial numbers from the scheme (serialized products),
3. start every operation and report each unit good with its serial number (units with an open defect cannot be booked),
4. the order completes with the last operation,
5. the finished units are received into stock with their serial numbers.

## Serialized or not
Tick **Serialized** and every unit gets its own unique number from the scheme, booked one unit at a time (the
operator terminal has a *Unit serial number* field). Leave it off and only quantities are booked.

## API
- `GET /api/v1/product-projects` list, `GET /api/v1/product-projects/template?productCode=X` the sample as JSON
- `POST /api/v1/product-projects` create from that JSON (change codes, components, operations first)
- `POST /api/v1/product-projects/walkthrough` `{ "productId": "...", "quantity": 3 }`

## Not included (gaps)
Variants, several BOM alternatives, quality checkpoints and tools in the generated routing, stock for the
components (the sample order backflushes without stock, so the stock shows a shortage warning), and an undo of a
project. Use the normal screens to refine the product afterwards.
