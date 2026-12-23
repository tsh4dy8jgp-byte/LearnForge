# For the person on duty

`k` stands for `kubectl -n booking`. First end the harm, then look for the cause. Write down each step with its time.

## Release and way back

```sh
k delete job migrate --ignore-not-found
kubectl diff -k k8s/overlays/production
kubectl apply -k k8s/overlays/production
k rollout status deployment/web
```

New pods get visitors only when the migration is done. Way back: `k rollout undo deployment/web deployment/worker`, then correct the version in Git. The tables stay as they are: every version works with the tables of the next one.

## VisitorsGetErrors

1. Was there a release in the last hour? `k rollout history deployment/web`. Go back.
2. `k get pods`. Is `db-0` ready? If not: `k describe pod db-0`, `k logs db-0`.
3. `k logs -l app=web --tail=200 | grep '"level": "error"'` shows route, kind of error and trace ID.

## PagesAreSlow

1. Which route? Look at `http_request_seconds` by `route`.
2. `k exec db-0 -- sh -c 'psql -U $POSTGRES_USER -d $POSTGRES_DB -c "SELECT now() - query_start AS age, state, left(query, 80) FROM pg_stat_activity ORDER BY 1 DESC NULLS LAST LIMIT 10"'`
3. Is the autoscaler at its limit? `k get hpa`. More pods do not help if the database is the bottleneck.

## MailsAreWaiting

1. `k logs deploy/worker --tail=50`. `mail_failed` names the kind of error.
2. The mail server is down: nothing is lost. Mails are tried again after 1, 2, 4 and 8 minutes, then they are set aside as `dead`.
3. When it is back, start the ones that were set aside again: `UPDATE job SET state = 'waiting', tries = 0, run_at = now() AT TIME ZONE 'utc' WHERE state = 'dead';`

## BackupIsMissing

1. `k get jobs`, `k logs job/NAME`. Often the volume is full.
2. Make one now: `k create job --from=cronjob/backup backup-by-hand`

## Restore

Practised each month. Restore into a new database, look at it, then connect the app.

```sh
k create job --from=cronjob/backup before-restore
k exec db-0 -- sh -c 'createdb -U $POSTGRES_USER restored'
k exec -i db-0 -- sh -c 'pg_restore -U $POSTGRES_USER -d restored --exit-on-error' < booking-20270115-021700.dump
k exec db-0 -- sh -c 'psql -U $POSTGRES_USER -d restored -c "SELECT count(*) FROM booking"'
```

Then change the name of the database in `DATABASE_URL` of the Secret `booking` and start web and worker again with `k rollout restart deployment/web deployment/worker`.
