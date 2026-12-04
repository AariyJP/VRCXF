<template>
    <div class="friend-view x-container">
        <div
            v-if="settingsReady"
            class="friend-view__toolbar max-[720px]:flex-col max-[720px]:items-stretch max-[720px]:gap-3">
            <Tabs v-model="activeSegment" class="friend-view__tabs max-[720px]:hidden">
                <TabsList>
                    <TabsTrigger v-for="option in segmentedOptions" :key="option.value" :value="option.value">
                        {{ option.label }}
                    </TabsTrigger>
                </TabsList>
            </Tabs>
            <div class="min-[721px]:hidden w-full [&_[data-slot=native-select-wrapper]]:w-full">
                <NativeSelect v-model="activeSegment" class="w-full">
                    <NativeSelectOption v-for="option in segmentedOptions" :key="option.value" :value="option.value">
                        {{ option.label }}
                    </NativeSelectOption>
                </NativeSelect>
            </div>
            <div class="friend-view__actions max-[720px]:w-full">
                <InputGroupSearch
                    v-model="searchTerm"
                    class="friend-view__search"
                    :placeholder="t('view.friends_locations.search_placeholder')" />
                <TooltipWrapper content="インスタンス情報を更新" side="top">
                    <Button
                        class="rounded-full"
                        size="icon"
                        variant="ghost"
                        ariaLabel="インスタンス情報を更新"
                        :disabled="refreshingInstances"
                        @click="refreshInstances">
                        <RefreshCw :class="{ 'animate-spin': refreshingInstances }" />
                    </Button>
                </TooltipWrapper>
                <TooltipWrapper :content="t('view.charts.instance_activity.settings.header')" side="top">
                    <div>
                        <Popover>
                            <PopoverTrigger asChild>
                                <Button
                                    class="rounded-full mr-2"
                                    size="icon"
                                    variant="ghost"
                                    :ariaLabel="t('view.charts.instance_activity.settings.header')">
                                    <Settings />
                                </Button>
                            </PopoverTrigger>
                            <PopoverContent side="bottom" class="w-87.5">
                                <div class="friend-view__settings">
                                    <Field orientation="horizontal" class="friend-view__settings-row">
                                        <FieldLabel class="friend-view__settings-label">{{
                                            t('view.friends_locations.separate_same_instance_friends')
                                        }}</FieldLabel>
                                        <FieldContent class="items-end">
                                            <Switch v-model="showSameInstance" />
                                        </FieldContent>
                                    </Field>
                                    <Field orientation="horizontal" class="friend-view__settings-row">
                                        <FieldLabel class="friend-view__settings-label">{{
                                            t('view.settings.appearance.appearance.show_cosmetics')
                                        }}</FieldLabel>
                                        <FieldContent class="items-end">
                                            <Switch v-model="showCosmetics" />
                                        </FieldContent>
                                    </Field>
                                    <Field orientation="horizontal" class="friend-view__settings-row">
                                        <FieldLabel class="friend-view__settings-label">
                                            {{ t('view.friends_locations.scale') }}
                                        </FieldLabel>
                                        <FieldContent>
                                            <div class="friend-view__scale-control">
                                                <span class="friend-view__scale-value"
                                                    >{{ cardScalePercentLabel }}&nbsp;</span
                                                >
                                                <Slider
                                                    v-model="cardScaleValue"
                                                    class="friend-view__slider"
                                                    :min="0.6"
                                                    :max="1.0"
                                                    :step="0.01" />
                                            </div>
                                        </FieldContent>
                                    </Field>
                                    <Field orientation="horizontal" class="friend-view__settings-row">
                                        <FieldLabel class="friend-view__settings-label">
                                            {{ t('view.friends_locations.spacing') }}
                                        </FieldLabel>
                                        <FieldContent>
                                            <div class="friend-view__scale-control">
                                                <span class="friend-view__scale-value"
                                                    >{{ cardSpacingPercentLabel }}&nbsp;</span
                                                >
                                                <Slider
                                                    v-model="cardSpacingValue"
                                                    class="friend-view__slider"
                                                    :min="0.25"
                                                    :max="1.0"
                                                    :step="0.05" />
                                            </div>
                                        </FieldContent>
                                    </Field>
                                </div>
                            </PopoverContent>
                        </Popover>
                    </div>
                </TooltipWrapper>
            </div>
        </div>
        <div v-else class="friend-view__toolbar friend-view__toolbar--loading">
            <span class="friend-view__loading-text">{{ t('view.friends_locations.loading_more') }}</span>
        </div>
        <div v-if="settingsReady && watchState.isFriendsLoaded" ref="scrollbarRef" class="friend-view__scroll">
            <div v-if="virtualRows.length" class="friend-view__virtual" :style="virtualListStyle">
                <template v-for="row in virtualRows" :key="String(row.key)">
                    <div class="friend-view__virtual-row" :class="`friend-view__virtual-row--${row.type}`">
                        <template v-if="row.type === 'header'">
                            <header class="friend-view__instance-header">
                                <div
                                    class="flex w-full min-w-0 cursor-pointer items-center gap-1.5"
                                    @click="showWorldDialog(getRowInstanceId(row))">
                                    <img
                                        v-if="getRowWorldThumbnail(row)"
                                        :src="getRowWorldThumbnail(row)"
                                        class="h-[1.2em] w-auto shrink-0 rounded-sm object-cover"
                                        loading="lazy" />
                                    <span class="text-md text-foreground min-w-0 truncate">{{
                                        getRowWorldName(row)
                                    }}</span>
                                </div>
                                <div class="flex w-full min-w-0 items-center gap-2">
                                    <template v-if="getRowLocationObject(row)">
                                        <InstanceCategory :location="getRowInstanceId(row)" />
                                        <InstanceName
                                            class="text-sm"
                                            :location-object="getRowLocationObject(row)"
                                            :display-name="getRowInstance(row)?.displayName"
                                            :current-user-id="userStore.currentUser.id" />
                                    </template>
                                    <InstanceInfo
                                        :key="getRowInstance(row)?.$fetchedAt"
                                        class="ml-auto shrink-0 flex-row-reverse text-sm"
                                        :location="getRowInstanceId(row)"
                                        :instance="getRowInstance(row)"
                                        :friendcount="getRowCount(row)" />
                                    <InstanceActionBar
                                        class="shrink-0"
                                        :location="getRowInstanceId(row)"
                                        :shortname="getRowLocationObject(row)?.shortName"
                                        :instance="getRowInstance(row)" />
                                </div>
                            </header>
                        </template>

                        <template v-else-if="row.type === 'group-header'">
                            <div
                                class="flex cursor-pointer select-none items-center gap-1.5 px-1 py-1.5 text-[13px] font-semibold hover:opacity-80"
                                @click="toggleGroupCollapse(row.groupKey)">
                                <ChevronDown
                                    class="size-4 shrink-0 transition-transform duration-200 ease-in-out"
                                    :class="{ '-rotate-90': row.collapsed }" />
                                <span class="min-w-0 truncate" :title="row.label">{{ row.label }}</span>
                                <span class="shrink-0 text-xs font-normal opacity-70">({{ row.count }})</span>
                            </div>
                        </template>

                        <template v-else-if="row.type === 'divider'">
                            <div class="friend-view__divider"><span class="friend-view__divider-text"></span></div>
                        </template>

                        <template v-else>
                            <div class="friend-view__row">
                                <FriendLocationCard
                                    v-for="card in getRowItems(row)"
                                    :key="card.key"
                                    :friend="card.friend"
                                    :card-scale="cardScale"
                                    :card-spacing="cardSpacing"
                                    :show-cosmetics="showCosmetics"
                                    :display-instance-info="card.displayInstanceInfo" />
                            </div>
                        </template>
                    </div>
                </template>
            </div>
            <div v-else class="friend-view__empty">
                <DataTableEmpty type="nomatch" />
            </div>
        </div>
        <div v-else class="friend-view__initial-loading">
            <Loader2 class="friend-view__loading-icon" :size="22" />
        </div>
    </div>
</template>

<script setup>
    import { useResizeObserver } from '@vueuse/core';
    import { computed, nextTick, onBeforeMount, onMounted, reactive, ref, watch } from 'vue';
    import { ChevronDown, Loader2, RefreshCw, Settings } from 'lucide-vue-next';
    import { Field, FieldContent, FieldLabel } from '@/components/ui/field';
    import { NativeSelect, NativeSelectOption } from '@/components/ui/native-select';
    import { Tabs, TabsList, TabsTrigger } from '@/components/ui/tabs';
    import { Button } from '@/components/ui/button';
    import { DataTableEmpty } from '@/components/ui/data-table';
    import { InputGroupSearch } from '@/components/ui/input-group';
    import { storeToRefs } from 'pinia';
    import { useI18n } from 'vue-i18n';

    import { Popover, PopoverContent, PopoverTrigger } from '../../components/ui/popover';
    import {
        useAppearanceSettingsStore,
        useFavoriteStore,
        useFriendStore,
        useInstanceStore,
        useLocationStore,
        useUserStore,
        useWorldStore
    } from '../../stores';
    import { showWorldDialog } from '../../coordinators/worldCoordinator';
    import { refreshInstancePlayerCount } from '../../coordinators/instanceCoordinator';
    import { Slider } from '../../components/ui/slider';
    import { Switch } from '../../components/ui/switch';
    import { getFriendsLocations } from '../../shared/utils/location.js';
    import { debounce, getFriendsSortFunction, parseLocation } from '../../shared/utils';

    import InstanceActionBar from '@/components/InstanceActionBar.vue';
    import InstanceCategory from '@/components/InstanceCategory.vue';
    import InstanceInfo from '@/components/InstanceInfo.vue';
    import InstanceName from '@/components/InstanceName.vue';
    import FriendLocationCard from './components/FriendsLocationsCard.vue';
    import configRepository from '../../services/config.js';
    import { watchState } from '../../services/watchState';
    import { userRequest } from '../../api';

    const { t } = useI18n();

    const friendStore = useFriendStore();
    const {
        onlineFriends,
        allFavoriteOnlineFriends,
        allFavoriteFriendIds,
        activeFriends,
        offlineFriends,
        friendsInSameInstance
    } = storeToRefs(friendStore);

    const appearanceSettingsStore = useAppearanceSettingsStore();
    const { isSidebarDivideByFriendGroup, sidebarFavoriteGroups, sidebarFavoriteGroupOrder, sidebarSortMethods } =
        storeToRefs(appearanceSettingsStore);

    const favoriteStore = useFavoriteStore();
    const { favoriteFriendGroups, groupedByGroupKeyFavoriteFriends, localFriendFavorites } = storeToRefs(favoriteStore);

    const instanceStore = useInstanceStore();
    const { lastInstanceApplied } = storeToRefs(instanceStore);

    const locationStore = useLocationStore();
    const { lastLocation } = storeToRefs(locationStore);

    const userStore = useUserStore();
    const { cachedWorlds } = useWorldStore();

    const collapsedGroups = reactive(new Set());

    const SEGMENTED_BASE_OPTIONS = [
        { label: t('view.friends_locations.online'), value: 'online' },
        { label: t('view.friends_locations.favorite'), value: 'favorite' },
        { label: t('view.friends_locations.same_instance'), value: 'same-instance' },
        { label: t('view.friends_locations.active'), value: 'active' },
        { label: t('view.friends_locations.offline'), value: 'offline' }
    ];

    const segmentedOptions = computed(() =>
        showSameInstance.value
            ? SEGMENTED_BASE_OPTIONS
            : SEGMENTED_BASE_OPTIONS.filter((option) => option.value !== 'same-instance')
    );

    const cardScale = ref(1);
    const cardScaleSlider = ref(1);
    const cardSpacingBase = ref(1);
    const applyCardScale = debounce((value) => {
        cardScale.value = value;
        configRepository.setString('VRCX_FriendLocationCardScale', value.toString());
    }, 500);
    const persistCardSpacing = debounce((value) => {
        configRepository.setString('VRCX_FriendLocationCardSpacing', value.toString());
    }, 500);

    const cardSpacing = computed({
        get: () => cardSpacingBase.value,
        set: (value) => {
            cardSpacingBase.value = value;
            persistCardSpacing(value);
        }
    });

    const cardScalePercentLabel = computed(() => `${Math.round(cardScaleSlider.value * 100)}%`);
    const cardSpacingPercentLabel = computed(() => `${Math.round(cardSpacing.value * 100)}%`);
    const cardScaleValue = computed({
        get: () => [cardScaleSlider.value],
        set: (value) => {
            const next = value?.[0];
            if (typeof next === 'number') {
                cardScaleSlider.value = next;
                applyCardScale(next);
            }
        }
    });
    const cardSpacingValue = computed({
        get: () => [cardSpacing.value],
        set: (value) => {
            const next = value?.[0];
            if (typeof next === 'number') {
                cardSpacing.value = next;
            }
        }
    });

    const showSameInstanceBase = ref(false);
    const showCosmeticsBase = ref(true);

    const showSameInstance = computed({
        get: () => showSameInstanceBase.value,
        set: (value) => {
            showSameInstanceBase.value = value;
            configRepository.setBool('VRCX_FriendLocationShowSameInstance', value);
        }
    });

    const showCosmetics = computed({
        get: () => showCosmeticsBase.value,
        set: (value) => {
            showCosmeticsBase.value = value;
            configRepository.setBool('VRCX_FriendLocationShowCosmetics', value);
        }
    });

    const settingsReady = ref(false);

    const activeSegment = ref('online');
    const searchTerm = ref('');

    const scrollbarRef = ref();
    const gridWidth = ref(0);
    let gridUpdateScheduled = false;

    const updateGridWidth = () => {
        const wrap = scrollbarRef.value;
        if (!wrap) {
            return;
        }

        gridWidth.value = wrap.clientWidth ?? 0;
    };

    const setupResizeHandling = () => {
        const wrap = scrollbarRef.value;
        if (!wrap) {
            return;
        }

        updateGridWidth();
    };

    useResizeObserver(scrollbarRef, (entries) => {
        const [entry] = entries;
        gridWidth.value = entry?.contentRect?.width ?? scrollbarRef.value?.clientWidth ?? 0;
    });

    const normalizedSearchTerm = computed(() => searchTerm.value.trim().toLowerCase());

    const toEntries = (list = [], instanceId) =>
        Array.isArray(list)
            ? list.map((friend) => ({
                  id: friend.id ?? friend.userId ?? friend.displayName,
                  friend,
                  instanceId
              }))
            : [];

    const getFriendIdentity = (friend) => friend?.id ?? friend?.userId ?? friend?.displayName ?? 'unknown';

    const getEntryIdentity = (entry) => entry?.id ?? getFriendIdentity(entry?.friend);

    const scheduleGridUpdate = () => {
        if (gridUpdateScheduled) {
            return;
        }

        gridUpdateScheduled = true;
        nextTick(() => {
            gridUpdateScheduled = false;
            updateGridWidth();
        });
    };

    const fetchedOwners = new Set();
    const resolveInstanceOwnerOptionally = (instanceId) => {
        if (!instanceId || instanceId === 'private') return null;

        const L = parseLocation(instanceId);
        let ownerId = L.userId;

        const cachedInstance = instanceStore.cachedInstances.get(instanceId);
        if (!ownerId && cachedInstance?.ownerId) {
            ownerId = cachedInstance.ownerId;
        }

        if (!ownerId && L.groupId) {
            ownerId = L.groupId;
        }

        if (ownerId && ownerId.startsWith('usr_')) {
            const friend = friendStore.friends.get(ownerId);
            if (friend) {
                return {
                    ...friend,
                    isOwner: true,
                    isFriendOwner: true
                };
            }

            const u = userStore.cachedUsers.get(ownerId);
            if (u) {
                return {
                    id: ownerId,
                    name: u.displayName || ownerId,
                    status: u.status,
                    ref: { ...u },
                    isOwner: true,
                    isFriendOwner: false
                };
            } else {
                if (!fetchedOwners.has(ownerId)) {
                    fetchedOwners.add(ownerId);
                    userRequest.getUser({ userId: ownerId }).catch(() => {});
                }
                return {
                    id: ownerId,
                    name: ownerId,
                    ref: { id: ownerId, statusDescription: 'Instance Owner' },
                    isOwner: true,
                    isFriendOwner: false
                };
            }
        }

        return null;
    };

    const buildInstanceCardItems = (group, displayInstanceInfo) => {
        const items = [];
        const ownerFriend = resolveInstanceOwnerOptionally(group.instanceId);

        if (ownerFriend) {
            items.push({
                key: `owner:${group.instanceId}`,
                friend: ownerFriend,
                displayInstanceInfo
            });
        }

        const friends = Array.isArray(group.friends) ? group.friends : [];
        for (const friend of friends) {
            items.push({
                key: `f:${friend?.id ?? friend?.userId ?? friend?.displayName ?? Math.random()}`,
                friend,
                displayInstanceInfo
            });
        }

        return items;
    };

    const sameInstanceGroups = computed(() => {
        const source = friendsInSameInstance?.value;
        if (!Array.isArray(source) || source.length === 0) return [];

        return source
            .map((group, index) => {
                if (!Array.isArray(group) || group.length === 0) return null;
                const friends = group;
                const instanceId = getFriendsLocations(friends, lastLocation.value) || `instance-${index + 1}`;
                return {
                    instanceId: String(instanceId),
                    friends
                };
            })
            .filter(Boolean);
    });

    const sameInstanceEntries = computed(() =>
        sameInstanceGroups.value.flatMap((group) => toEntries(group.friends, group.instanceId))
    );

    const uniqueEntries = (entries = []) => {
        const seen = new Set();
        return entries.filter((entry) => {
            const key = entry.id;
            if (!key) {
                return true;
            }
            if (seen.has(key)) {
                return false;
            }
            seen.add(key);
            return true;
        });
    };

    const displayedVipIds = computed(() => {
        const selectedGroups = sidebarFavoriteGroups.value;
        const hasFilter = selectedGroups.length > 0;
        if (!hasFilter) return allFavoriteFriendIds.value;

        const ids = new Set();
        const remoteFriendsByGroup = groupedByGroupKeyFavoriteFriends.value;
        for (const key of selectedGroups) {
            if (key.startsWith('local:')) {
                const groupName = key.slice(6);
                const userIds = localFriendFavorites.value?.[groupName];
                if (userIds) {
                    for (const id of userIds) ids.add(id);
                }
            } else if (remoteFriendsByGroup[key]) {
                for (const f of remoteFriendsByGroup[key]) ids.add(f.id);
            }
        }
        return ids;
    });

    const visibleFavoriteOnlineFriends = computed(() => {
        const selectedGroups = sidebarFavoriteGroups.value;
        if (selectedGroups.length === 0) {
            return allFavoriteOnlineFriends.value;
        }
        return allFavoriteOnlineFriends.value.filter((friend) => displayedVipIds.value.has(friend.id));
    });

    const onlineFriendsByGroupStatus = computed(() => {
        const selectedGroups = sidebarFavoriteGroups.value;
        if (selectedGroups.length === 0) {
            return onlineFriends.value
                .filter((f) => !allFavoriteFriendIds.value.has(f.id))
                .sort(getFriendsSortFunction(sidebarSortMethods.value));
        }
        const selectedIds = displayedVipIds.value;
        const nonFavOnline = onlineFriends.value.filter((f) => !selectedIds.has(f.id));
        const existingIds = new Set(nonFavOnline.map((f) => f.id));
        const unselectedGroupFriends = allFavoriteOnlineFriends.value.filter(
            (f) => !selectedIds.has(f.id) && !existingIds.has(f.id)
        );
        return [...nonFavOnline, ...unselectedGroupFriends].sort(getFriendsSortFunction(sidebarSortMethods.value));
    });

    const vipFriendsDivideByGroup = computed(() => {
        const remoteFriendsByGroup = groupedByGroupKeyFavoriteFriends.value;
        const selectedGroups = sidebarFavoriteGroups.value;
        const hasFilter = selectedGroups.length > 0;

        const groups = [];
        for (const key in remoteFriendsByGroup) {
            if (Object.hasOwn(remoteFriendsByGroup, key)) {
                if (hasFilter && !selectedGroups.includes(key)) continue;
                const groupName = favoriteFriendGroups.value.find((g) => g.key === key)?.displayName || '';
                const memberIds = new Set(remoteFriendsByGroup[key].map((f) => f.id));
                groups.push({ key, groupName, memberIds });
            }
        }
        for (const groupName in localFriendFavorites.value) {
            const selectedKey = `local:${groupName}`;
            if (hasFilter && !selectedGroups.includes(selectedKey)) continue;
            const userIds = localFriendFavorites.value[groupName];
            if (userIds?.length) {
                groups.push({ key: selectedKey, groupName, memberIds: new Set(userIds) });
            }
        }

        const result = [];
        for (const { key, groupName, memberIds } of groups) {
            const filteredFriends = visibleFavoriteOnlineFriends.value.filter((friend) => memberIds.has(friend.id));
            if (filteredFriends.length > 0) {
                result.push({ key, groupName, friends: filteredFriends });
            }
        }

        const order = sidebarFavoriteGroupOrder.value;
        return result.sort((a, b) => {
            const idxA = order.indexOf(a.key);
            const idxB = order.indexOf(b.key);
            if (idxA !== -1 && idxB !== -1) return idxA - idxB;
            if (idxA !== -1) return -1;
            if (idxB !== -1) return 1;
            return (a.key ?? '').localeCompare(b.key ?? '');
        });
    });

    const searchableEntries = computed(() =>
        uniqueEntries([
            ...toEntries(allFavoriteOnlineFriends.value),
            ...toEntries(onlineFriends.value),
            ...toEntries(activeFriends.value),
            ...toEntries(offlineFriends.value)
        ])
    );

    /**
     * @param groupKey
     */
    function toggleGroupCollapse(groupKey) {
        if (collapsedGroups.has(groupKey)) {
            collapsedGroups.delete(groupKey);
        } else {
            collapsedGroups.add(groupKey);
        }
    }

    const filteredFriends = computed(() => {
        if (normalizedSearchTerm.value) {
            return searchableEntries.value.filter(({ friend }) => {
                const haystack =
                    `${friend.displayName ?? friend.name ?? ''} ${friend.signature ?? ''} ${friend.worldName ?? ''}`.toLowerCase();
                return haystack.includes(normalizedSearchTerm.value);
            });
        }

        switch (activeSegment.value) {
            case 'online': {
                if (!showSameInstance.value) {
                    const sameEntries = sameInstanceEntries.value.map((entry) => ({
                        ...entry,
                        section: 'same-instance'
                    }));

                    const seenIds = new Set(
                        sameEntries
                            .map((entry) => entry.id)
                            .filter((id) => typeof id === 'string' || typeof id === 'number')
                    );

                    const remainingOnline = toEntries(onlineFriendsByGroupStatus.value)
                        .filter((entry) => {
                            if (!entry?.id) {
                                return true;
                            }
                            return !seenIds.has(entry.id);
                        })
                        .map((entry) => ({
                            ...entry,
                            section: 'online'
                        }));

                    return [...sameEntries, ...remainingOnline];
                }

                return toEntries(onlineFriendsByGroupStatus.value);
            }
            case 'favorite':
                return toEntries(visibleFavoriteOnlineFriends.value);
            case 'same-instance':
                return sameInstanceEntries.value;
            case 'active':
                return toEntries(activeFriends.value);
            case 'offline':
                return toEntries(offlineFriends.value);
            default:
                return [];
        }
    });

    const isSameInstanceView = computed(
        () => showSameInstance.value && activeSegment.value === 'same-instance' && !normalizedSearchTerm.value
    );

    const shouldMergeSameInstance = computed(
        () => !showSameInstance.value && activeSegment.value === 'online' && !normalizedSearchTerm.value
    );

    const displayInstanceInfo = computed(() => activeSegment.value !== 'active' && activeSegment.value !== 'offline');

    const buildSameInstanceGroups = (entries = []) => {
        if (!Array.isArray(entries) || entries.length === 0) {
            return [];
        }

        const grouped = new Map();

        for (const entry of entries) {
            const bucketId = entry.instanceId ?? entry.friend?.ref?.location ?? null;
            if (!bucketId) {
                continue;
            }
            if (!grouped.has(bucketId)) {
                grouped.set(bucketId, []);
            }
            grouped.get(bucketId).push(entry.friend);
        }

        return sameInstanceGroups.value
            .filter((group) => grouped.has(group.instanceId))
            .map((group) => ({
                instanceId: group.instanceId,
                friends: grouped.get(group.instanceId) ?? []
            }));
    };

    const sameInstanceGroupsForVirtual = computed(() => {
        if (!isSameInstanceView.value) {
            return [];
        }
        return buildSameInstanceGroups(filteredFriends.value);
    });

    const mergedEntriesBySection = computed(() => {
        if (!shouldMergeSameInstance.value) {
            return {
                sameInstance: [],
                online: []
            };
        }

        const sameInstance = [];
        const online = [];
        for (const entry of filteredFriends.value) {
            if (entry.section === 'same-instance') {
                sameInstance.push(entry);
            } else {
                online.push(entry);
            }
        }

        return {
            sameInstance,
            online
        };
    });

    const mergedSameInstanceEntries = computed(() => {
        return mergedEntriesBySection.value.sameInstance;
    });

    const mergedOnlineEntries = computed(() => {
        return mergedEntriesBySection.value.online;
    });

    const mergedSameInstanceGroups = computed(() => {
        if (!shouldMergeSameInstance.value) {
            return [];
        }
        return buildSameInstanceGroups(mergedSameInstanceEntries.value);
    });

    const computeGridLayout = (count = 1, options = {}) => {
        const baseWidth = 220;
        const baseGap = 14;
        const scale = cardScale.value;
        const spacing = cardSpacing.value;
        const minWidth = baseWidth * scale;
        const gap = Math.max(6, (baseGap + (scale - 1) * 10) * spacing);
        const containerWidth = Math.max(gridWidth.value ?? 0, 0);
        const itemCount = Math.max(Number(count) || 0, 0);
        const safeCount = itemCount > 0 ? itemCount : 1;
        const maxColumns = Math.max(1, Math.floor((containerWidth + gap) / (minWidth + gap)) || 1);
        const preferredColumns = options?.preferredColumns;
        const requestedColumns = preferredColumns
            ? Math.max(1, Math.min(Math.round(preferredColumns), maxColumns))
            : maxColumns;
        const columns = Math.max(1, Math.min(safeCount, requestedColumns));
        const forceStretch = Boolean(options?.forceStretch);
        const disableAutoStretch = Boolean(options?.disableAutoStretch);
        const matchMaxColumnWidth = Boolean(options?.matchMaxColumnWidth);
        const shouldStretch = !disableAutoStretch && (forceStretch || itemCount >= maxColumns);

        let cardWidth = minWidth;
        const maxColumnWidth = maxColumns > 0 ? (containerWidth - gap * (maxColumns - 1)) / maxColumns : minWidth;

        if (shouldStretch && columns > 0) {
            const columnsWidth = containerWidth - gap * (columns - 1);
            const rawWidth = columnsWidth > 0 ? columnsWidth / columns : minWidth;

            if (Number.isFinite(rawWidth) && rawWidth > 0) {
                cardWidth = Math.max(minWidth, rawWidth);
            }
        } else if (matchMaxColumnWidth && Number.isFinite(maxColumnWidth) && maxColumnWidth > 0) {
            cardWidth = Math.max(minWidth, maxColumnWidth);
        }

        return {
            minWidth,
            gap,
            columns,
            cardWidth
        };
    };

    const gridStyle = computed(() => {
        return (count = 1, options = {}) => {
            const { minWidth, gap, cardWidth, columns } = computeGridLayout(count, options);
            return {
                '--friend-card-min-width': `${Math.round(minWidth)}px`,
                '--friend-card-gap': `${Math.round(gap)}px`,
                '--friend-card-target-width': `${Math.round(cardWidth)}px`,
                '--friend-grid-columns': `${columns}`,
                '--friend-card-spacing': `${cardSpacing.value.toFixed(2)}`
            };
        };
    });

    const chunkCardItems = (items = [], keyPrefix = 'row') => {
        const safeItems = Array.isArray(items) ? items : [];
        if (!safeItems.length) {
            return [];
        }
        const { columns } = computeGridLayout(safeItems.length, { matchMaxColumnWidth: true });
        const safeColumns = Math.max(1, columns || 1);
        /** @type {VirtualRow[]} */
        const rows = [];

        for (let index = 0; index < safeItems.length; index += safeColumns) {
            rows.push({
                type: 'cards',
                key: `${keyPrefix}:${index}`,
                items: safeItems.slice(index, index + safeColumns)
            });
        }

        return rows;
    };

    const isFavoriteDivideByGroup = computed(
        () => isSidebarDivideByFriendGroup.value && activeSegment.value === 'favorite' && !normalizedSearchTerm.value
    );

    /**
     * @typedef {{ type: 'cards'; key: string; items: any[] }
     *     | { type: 'header'; key: string; instanceId: string; count: number }
     *     | { type: 'divider'; key: string }
     *     | { type: 'group-header'; key: string; label: string; count: number; groupKey: string; collapsed: boolean }} VirtualRow
     */

    const virtualRows = computed(() => {
        /** @type {VirtualRow[]} */
        const rows = [];

        if (isSameInstanceView.value) {
            for (const group of sameInstanceGroupsForVirtual.value) {
                rows.push({
                    type: 'header',
                    key: `h:${group.instanceId}`,
                    instanceId: group.instanceId,
                    count: Array.isArray(group.friends) ? group.friends.length : 0
                });

                const items = buildInstanceCardItems(group, true);
                if (items.length) {
                    rows.push(...chunkCardItems(items, `g:${group.instanceId}`));
                }
            }

            return rows;
        }

        if (shouldMergeSameInstance.value) {
            for (const group of mergedSameInstanceGroups.value) {
                rows.push({
                    type: 'header',
                    key: `h:${group.instanceId}`,
                    instanceId: group.instanceId,
                    count: Array.isArray(group.friends) ? group.friends.length : 0
                });

                const items = buildInstanceCardItems(group, false);
                if (items.length) {
                    rows.push(...chunkCardItems(items, `mg:${group.instanceId}`));
                }
            }

            if (mergedSameInstanceGroups.value.length && mergedOnlineEntries.value.length) {
                rows.push({ type: 'divider', key: 'divider:merged' });
            }

            const online = mergedOnlineEntries.value;
            if (online.length) {
                const items = online.map((entry) => ({
                    key: `e:${getEntryIdentity(entry)}`,
                    friend: entry.friend,
                    displayInstanceInfo: displayInstanceInfo.value
                }));
                rows.push(...chunkCardItems(items, 'o:merged'));
            }

            return rows;
        }

        if (isFavoriteDivideByGroup.value) {
            for (const group of vipFriendsDivideByGroup.value) {
                const isCollapsed = collapsedGroups.has(group.key);
                rows.push({
                    type: 'group-header',
                    key: `gh:${group.key}`,
                    label: group.groupName,
                    count: group.friends.length,
                    groupKey: group.key,
                    collapsed: isCollapsed
                });
                if (!isCollapsed) {
                    const items = group.friends.map((friend) => ({
                        key: `fg:${group.key}:${getFriendIdentity(friend)}`,
                        friend,
                        displayInstanceInfo: displayInstanceInfo.value
                    }));
                    rows.push(...chunkCardItems(items, `vg:${group.key}`));
                }
            }
            return rows;
        }

        const entries = filteredFriends.value;
        if (entries.length) {
            const items = entries.map((entry) => ({
                key: `e:${getEntryIdentity(entry)}`,
                friend: entry.friend,
                displayInstanceInfo: displayInstanceInfo.value
            }));
            rows.push(...chunkCardItems(items, 'r:all'));
        }
        return rows;
    });

    const virtualListStyle = computed(() => {
        const styleFn = gridStyle.value;
        const total = filteredFriends.value.length;

        // Use matchMaxColumnWidth so rows don't collapse to minWidth on short rows.
        const vars = typeof styleFn === 'function' ? styleFn(total, { matchMaxColumnWidth: true }) : {};
        return {
            ...vars
        };
    });

    const getRowItems = (row) => (row && Array.isArray(row.items) ? row.items : []);

    const refreshingInstances = ref(false);
    const refreshInstances = async () => {
        const locations = new Set();
        for (const row of virtualRows.value) {
            if (row.type === 'header') {
                locations.add(row.instanceId);
            }
            for (const card of getRowItems(row)) {
                const location = card.friend?.ref?.location;
                if (location) {
                    locations.add(location);
                }
            }
        }
        refreshingInstances.value = true;
        try {
            await Promise.allSettled([...locations].map(refreshInstancePlayerCount));
        } finally {
            refreshingInstances.value = false;
        }
    };
    const getRowInstanceId = (row) => (row && row.type === 'header' ? row.instanceId : '');
    const getRowCount = (row) => (row && row.type === 'header' ? row.count : 0);
    const locationObjectCache = new Map();
    const getRowLocationObject = (row) => {
        const instanceId = getRowInstanceId(row);
        if (!instanceId) {
            return null;
        }
        if (!locationObjectCache.has(instanceId)) {
            locationObjectCache.set(instanceId, parseLocation(instanceId));
        }
        return locationObjectCache.get(instanceId);
    };
    const getRowInstance = (row) => {
        void lastInstanceApplied.value;
        if (!row || row.type !== 'header' || !row.instanceId) {
            return null;
        }
        return instanceStore.cachedInstances.get(row.instanceId) || null;
    };
    const getRowWorldName = (row) => {
        const worldName = getRowInstance(row)?.world?.name;
        if (worldName) {
            return worldName;
        }
        const locationObject = getRowLocationObject(row);
        if (!locationObject?.worldId) {
            return '';
        }
        return cachedWorlds.get(locationObject.worldId)?.name || locationObject.worldId;
    };
    const getRowWorldThumbnail = (row) => {
        const worldId = getRowLocationObject(row)?.worldId;
        const url =
            getRowInstance(row)?.world?.thumbnailImageUrl || (worldId && cachedWorlds.get(worldId)?.thumbnailImageUrl);
        return url ? url.replace('256', '128') : '';
    };

    watch([searchTerm, activeSegment], () => {
        scheduleGridUpdate();
    });

    watch(showSameInstance, (value) => {
        if (!settingsReady.value) {
            return;
        }
        if (!value && activeSegment.value === 'same-instance') {
            activeSegment.value = 'online';
        }

        scheduleGridUpdate();
    });

    watch(
        () => filteredFriends.value.length,
        () => {
            scheduleGridUpdate();
        }
    );

    watch([cardScale, cardSpacing], () => {
        if (!settingsReady.value) {
            return;
        }
        scheduleGridUpdate();
    });

    onMounted(() => {
        nextTick(() => {
            setupResizeHandling();
            scheduleGridUpdate();
        });
    });

    async function loadInitialSettings() {
        try {
            const [storedScale, storedSpacing, storedShowSameInstance, storedShowCosmetics] = await Promise.all([
                configRepository.getString('VRCX_FriendLocationCardScale', '1'),
                configRepository.getString('VRCX_FriendLocationCardSpacing', '1'),
                configRepository.getBool('VRCX_FriendLocationShowSameInstance', null),
                configRepository.getBool('VRCX_FriendLocationShowCosmetics', true)
            ]);

            const parsedScale = parseFloat(storedScale);
            if (!Number.isNaN(parsedScale) && parsedScale > 0) {
                cardScale.value = Math.max(0.6, parsedScale);
                cardScaleSlider.value = cardScale.value;
            }

            const parsedSpacing = parseFloat(storedSpacing);
            if (!Number.isNaN(parsedSpacing) && parsedSpacing > 0) {
                cardSpacingBase.value = parsedSpacing;
            }

            if (storedShowSameInstance !== null && storedShowSameInstance !== undefined) {
                showSameInstanceBase.value = Boolean(storedShowSameInstance);
            }
            showCosmeticsBase.value = Boolean(storedShowCosmetics);
        } catch (error) {
            console.error('Failed to load Friend Location preferences', error);
        } finally {
            settingsReady.value = true;
            nextTick(() => {
                setupResizeHandling();
                scheduleGridUpdate();
            });
        }
    }

    onBeforeMount(() => {
        loadInitialSettings();
    });
</script>

<style scoped>
    .friend-view {
        display: grid;
        grid-template-rows: auto 1fr;
        gap: 16px;
        min-height: 0;
        height: 100%;
        overflow: hidden;
    }

    .friend-view.x-container {
        overflow: hidden;
    }

    .friend-view__toolbar {
        display: flex;
        gap: 20px;
        align-items: center;
        padding: 8px 2px 0 2px;
    }

    .friend-view__tabs {
        gap: 0;
    }

    .friend-view__toolbar--loading {
        justify-content: flex-end;
        font-size: 13px;
        font-weight: 500;
    }

    .friend-view__settings {
        display: grid;
        gap: 12px;
    }

    .friend-view__loading-text {
        padding-right: 12px;
    }

    .friend-view__actions {
        display: flex;
        align-items: center;
        gap: 12px;
        flex: 1;
        flex-wrap: wrap;
        justify-content: flex-end;
    }

    .friend-view__virtual {
        width: 100%;
        padding: 2px;
        box-sizing: border-box;
    }

    .friend-view__virtual-row {
        width: 100%;
        box-sizing: border-box;
        padding-bottom: calc(var(--friend-card-gap, 14px) - 4px);
    }

    .friend-view__virtual-row--header {
        padding: 4px 8px;
        padding-bottom: calc(var(--friend-card-gap, 14px) - 4px);
    }

    .friend-view__virtual-row--divider {
        padding: 16px 4px;
        padding-bottom: calc(var(--friend-card-gap, 14px) - 4px);
    }

    .friend-view__virtual-row--cards {
        padding: 2px;
        padding-bottom: calc(var(--friend-card-gap, 14px) - 4px);
    }

    .friend-view__row {
        display: grid;
        grid-template-columns: repeat(
            var(--friend-grid-columns, 1),
            minmax(var(--friend-card-min-width, 200px), var(--friend-card-target-width, 1fr))
        );
        gap: var(--friend-card-gap, 14px);
        justify-content: start;
        padding: 2px;
        box-sizing: border-box;
    }

    .friend-view__settings-label {
        font-size: 13px;
        font-weight: 500;
        margin-right: 8px;
    }

    .friend-view__settings-row {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
    }

    .friend-view__scale-control {
        display: flex;
        align-items: center;
        gap: 8px;
        min-width: 160px;
    }

    .friend-view__scale-value {
        font-size: 12px;
        font-weight: 600;
        min-width: 42px;
        text-align: right;
    }

    .friend-view__slider {
        width: 160px;
        margin-right: 12px;
    }

    .friend-view__search {
        width: 240px;
        flex: 1;
    }

    .friend-view__scroll {
        overflow: auto;
        min-height: 0;
        height: 100%;
    }

    .friend-view__initial-loading {
        display: grid;
        place-items: center;
        min-height: 240px;
    }

    .friend-view__instance-header {
        display: flex;
        flex-direction: column;
        align-items: flex-start;
        gap: 4px;
        width: 100%;
        min-width: 0;
        max-width: 100%;
        padding: 4px 2px;
    }

    .friend-view__divider {
        display: flex;
        align-items: center;
        gap: 12px;
        font-size: 13px;
        font-weight: 600;
    }

    .friend-view__divider::before,
    .friend-view__divider::after {
        content: '';
        flex: 1;
        height: 1px;
    }

    .friend-view__divider-text {
        flex: none;
    }

    .friend-view__virtual-row--group-header {
        padding: 2px;
        padding-bottom: calc(var(--friend-card-gap, 14px) - 8px);
    }

    .friend-view__empty {
        display: grid;
        place-items: center;
        min-height: 240px;
        font-size: 15px;
        letter-spacing: 0.5px;
    }

    .friend-view__loading-icon {
        animation: spin 1s linear infinite;
    }

    @keyframes spin {
        from {
            transform: rotate(0);
        }
        to {
            transform: rotate(360deg);
        }
    }
</style>
