BEGIN;

DROP TABLE IF EXISTS "ToDoItem";
DROP TABLE IF EXISTS "ToDoList";
DROP TABLE IF EXISTS "ToDoUser";

CREATE TABLE "ToDoUser"
(
    "UserId" UUID NOT NULL,
    "TelegramUserId" BIGINT NOT NULL,
    "TelegramUserName" VARCHAR(255) NOT NULL,
    "RegisteredAt" TIMESTAMP WITH TIME ZONE NOT NULL,
    CONSTRAINT "PK_ToDoUser" PRIMARY KEY ("UserId")
);

CREATE TABLE "ToDoList"
(
    "Id" UUID NOT NULL,
    "Name" VARCHAR(10) NOT NULL,
    "UserId" UUID NOT NULL,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL,
    CONSTRAINT "PK_ToDoList" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ToDoList_ToDoUser_UserId"
        FOREIGN KEY ("UserId")
        REFERENCES "ToDoUser" ("UserId")
);

CREATE TABLE "ToDoItem"
(
    "Id" UUID NOT NULL,
    "UserId" UUID NOT NULL,
    "Name" VARCHAR(100) NOT NULL,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL,
    "Deadline" TIMESTAMP WITH TIME ZONE NOT NULL,
    "ListId" UUID NULL,
    "State" INT NOT NULL,
    "StateChangedAt" TIMESTAMP WITH TIME ZONE NULL,
    CONSTRAINT "PK_ToDoItem" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_ToDoItem_State"
        CHECK ("State" IN (0, 1)),
    CONSTRAINT "FK_ToDoItem_ToDoUser_UserId"
        FOREIGN KEY ("UserId")
        REFERENCES "ToDoUser" ("UserId"),
    CONSTRAINT "FK_ToDoItem_ToDoList_ListId"
        FOREIGN KEY ("ListId")
        REFERENCES "ToDoList" ("Id")
);

CREATE UNIQUE INDEX "UX_ToDoUser_TelegramUserId"
    ON "ToDoUser" ("TelegramUserId");

CREATE INDEX "IX_ToDoList_UserId"
    ON "ToDoList" ("UserId");

CREATE INDEX "IX_ToDoItem_UserId"
    ON "ToDoItem" ("UserId");

CREATE INDEX "IX_ToDoItem_ListId"
    ON "ToDoItem" ("ListId");

COMMIT;
