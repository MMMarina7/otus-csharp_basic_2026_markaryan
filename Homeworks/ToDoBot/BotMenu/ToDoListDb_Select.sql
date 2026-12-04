-- Тестовые параметры для выполнения запросов через psql.
\set user_id '11111111-1111-1111-1111-111111111111'
\set item_id '10000000-0000-0000-0000-000000000001'
\set task_name 'Купить продукты'
\set name_prefix 'Куп'

-- IToDoRepository.GetAllByUserIdAsync
SELECT
    task."Id",
    task."Name",
    task."CreatedAt",
    task."Deadline",
    task."State",
    task."StateChangedAt",
    task."UserId",
    app_user."TelegramUserId",
    app_user."TelegramUserName",
    app_user."RegisteredAt",
    task."ListId",
    list."Name" AS "ListName",
    list."CreatedAt" AS "ListCreatedAt"
FROM "ToDoItem" AS task
INNER JOIN "ToDoUser" AS app_user
    ON app_user."UserId" = task."UserId"
LEFT JOIN "ToDoList" AS list
    ON list."Id" = task."ListId"
WHERE task."UserId" = :'user_id'::UUID
ORDER BY task."CreatedAt";

-- IToDoRepository.GetActiveByUserIdAsync
SELECT
    task."Id",
    task."Name",
    task."CreatedAt",
    task."Deadline",
    task."State",
    task."StateChangedAt",
    task."UserId",
    task."ListId"
FROM "ToDoItem" AS task
WHERE task."UserId" = :'user_id'::UUID
  AND task."State" = 0
ORDER BY task."CreatedAt";

-- IToDoRepository.GetAsync
SELECT
    task."Id",
    task."Name",
    task."CreatedAt",
    task."Deadline",
    task."State",
    task."StateChangedAt",
    task."UserId",
    app_user."TelegramUserId",
    app_user."TelegramUserName",
    app_user."RegisteredAt",
    task."ListId",
    list."Name" AS "ListName",
    list."CreatedAt" AS "ListCreatedAt"
FROM "ToDoItem" AS task
INNER JOIN "ToDoUser" AS app_user
    ON app_user."UserId" = task."UserId"
LEFT JOIN "ToDoList" AS list
    ON list."Id" = task."ListId"
WHERE task."Id" = :'item_id'::UUID;

-- IToDoRepository.ExistsByNameAsync
SELECT EXISTS
(
    SELECT 1
    FROM "ToDoItem" AS task
    WHERE task."UserId" = :'user_id'::UUID
      AND LOWER(task."Name") = LOWER(:'task_name')
) AS "Exists";

-- IToDoRepository.CountActiveAsync
SELECT COUNT(*) AS "ActiveTaskCount"
FROM "ToDoItem" AS task
WHERE task."UserId" = :'user_id'::UUID
  AND task."State" = 0;

-- IToDoRepository.FindAsync.
-- В приложении predicate ищет задачи по началу названия без учёта регистра.
SELECT
    task."Id",
    task."Name",
    task."CreatedAt",
    task."Deadline",
    task."State",
    task."StateChangedAt",
    task."UserId",
    task."ListId"
FROM "ToDoItem" AS task
WHERE task."UserId" = :'user_id'::UUID
  AND task."Name" ILIKE :'name_prefix' || '%'
ORDER BY task."CreatedAt";
