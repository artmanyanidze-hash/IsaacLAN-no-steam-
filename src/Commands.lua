local mod=RegisterMod("LAN Command Status",1)
local game=Game()
local host=HOST_MODE
local enabled=CONSOLE_MODE
local ask,armed,done,note,expires,run=0,"-","-","",0,0
local pending=nil
local function roster()
 local ps,seen={},{}
 for i=0,game:GetNumPlayers()-1 do
  local p=Isaac.GetPlayer(i)
  p=p:GetMainTwin() or p
  local k=GetPtrHash(p)
  if not seen[k] then ps[#ps+1]=p;seen[k]=true end
 end
 return ps
end
local function msg(s)
 note=s;expires=Isaac.GetFrameCount()+125
 Isaac.DebugString("[LAN20] "..s)
end
local function seed()return tostring(game:GetSeeds():GetStartSeed()) end
local function status(f,n)
 mod:SaveData(table.concat({seed(),f,n,ask,armed,done,run}," "))
end
local god=false
mod:AddCallback(ModCallbacks.MC_ENTITY_TAKE_DMG,function(_,entity)
 if god and entity:ToPlayer() then return false end
end,EntityType.ENTITY_PLAYER)
mod:AddCallback(ModCallbacks.MC_EVALUATE_CACHE,function(_,p,flag)
 if enabled and flag==CacheFlag.CACHE_DAMAGE then
  local bonus=p:GetData().lan20Damage
  if bonus then p.Damage=p.Damage+bonus/100 end
 end
end)
local actions={
 soul=function(p,x)p:AddSoulHearts(x) end,
 black=function(p,x)p:AddBlackHearts(x) end,
 god=function()god=not god end,
 damage=function(p,x)
  local data=p:GetData()
  data.lan20Damage=(data.lan20Damage or 0)+x
  p:AddCacheFlags(CacheFlag.CACHE_DAMAGE)
  p:EvaluateItems()
 end,
 coins=function(p,x)p:AddCoins(x) end,
 bombs=function(p,x)p:AddBombs(x) end,
 keys=function(p,x)p:AddKeys(x) end,
 heal=function(p,x)p:AddHearts(x) end,
 give=function(p,x)p:AddCollectible(x,0,true) end,
 restart=function(p)
  Isaac.DebugString("[Restart20] stage "..game:GetLevel():GetStage().." seed "..seed())
  p:UseActiveItem(CollectibleType.COLLECTIBLE_FORGET_ME_NOW,UseFlag.USE_NOANIM | UseFlag.USE_NOANNOUNCER | UseFlag.USE_NOHUD,-1)
 end,
 ping=function()end
}
for _,suffix in ipairs({"","a","b","c","d"}) do
 actions["stage"..suffix]=function(_,x) Isaac.ExecuteCommand("stage "..x..suffix) end
end
mod:AddCallback(ModCallbacks.MC_POST_GAME_STARTED,function()
 god=false;run=run+1;ask=0;armed="-";done="-";pending=nil;note=""
 if enabled then Isaac.DebugString("[LAN20] inbox="..tostring(LAN20Inbox~=nil));status(game:GetFrameCount(),#roster()) end
end)
mod:AddCallback(ModCallbacks.MC_PRE_GAME_EXIT,function()if enabled then mod:SaveData("off") end end)
mod:AddCallback(ModCallbacks.MC_POST_RENDER,function()
 if not enabled then return end
 if host and Input.IsButtonTriggered(Keyboard.KEY_F10,0) then
  ask=ask+1;msg("LAN console - P1")
  status(game:GetFrameCount(),#roster())
 end
 if Isaac.GetFrameCount()<expires then Isaac.RenderText(note,44,74,1,0.86,0.42,1) end
end)
mod:AddCallback(ModCallbacks.MC_POST_UPDATE,function()
 if not enabled then return end
 local f=game:GetFrameCount()
 if pending and f>=pending.f then
  local q=pending;pending=nil
  local ps=roster()
  if f==q.f and q.commit and #ps==q.n and ps[q.index] then
   done=q.id
   actions[q.cmd](ps[q.index],q.value)
   if q.cmd=="god" then msg(god and "GOD ON" or "GOD OFF")
   elseif q.cmd=="damage" then msg("Damage +"..(q.value/100).." P"..q.index)
   else msg("LAN OK  "..q.cmd.." "..q.value.."  P"..q.index.."  frame "..f) end
  else msg("LAN cancelled") end
  armed="-";status(f,#ps)
 end
 if f%5~=0 then return end
 local n=#roster()
 if f%10==0 then status(f,n) end
 if not LAN20Inbox or not LAN20Inbox:HasData() then return end
 local s=LAN20Inbox:LoadData()
 local phase,id,world,frame,count,cmd,num,idx,epoch=s:match("^(%u+) (%x+) (%-?%d+) (%d+) (%d+) (%a+) (%d+) (%d+) (%d+)$")
 if not id or id==done or world~=seed() or tonumber(epoch)~=run then return end
 if phase=="LOCAL" and host and cmd=="restart" and count=="1" and n==1 and not pending then
  local t=tonumber(frame)
  if t>f and t<=f+30 then pending={id=id,f=t,n=1,index=1,cmd=cmd,value=0,commit=true} end
  return
 end
 if phase=="CANCEL" and armed==id then armed="-";pending=nil;status(f,n);return end
 local target,x,i=tonumber(frame),tonumber(num),tonumber(idx)
 if phase=="GO" and pending and armed==id and target==pending.f then pending.commit=true;return end
 if phase~="ARM" or pending or tonumber(count)~=n or i<1 or i>n or target<f+20 or target>f+300 or not actions[cmd] then return end
 if cmd:sub(1,5)=="stage" then
  if x<1 or x>13 or (cmd=="stagea" and x>8 and x~=10 and x~=11) or (cmd=="stageb" and x>8) or ((cmd=="stagec" or cmd=="staged") and x>6) then return end
 elseif cmd=="give" then
  if x<1 or x>732 or not Isaac.GetItemConfig():GetCollectible(x) then return end
 elseif cmd=="damage" then
  if x<1 or x>99999 then return end
 elseif x>99 then return end
 pending={id=id,f=target,n=n,index=i,cmd=cmd,value=x}
 armed=id;status(f,n)
end)

